using System.Collections;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Shouldly.Equivalency.SourceGeneration.Tests;

/// <summary>
/// The generator runs on every keystroke. An edit that changes no shape mustn't make it write them again, and one that
/// does must.
/// </summary>
public class IncrementalTests
{
    private const string Code =
        """
        [assembly: GenerateEquivalencyShape(typeof(IDisposable))]
        public class Value { public int Id { get; set; } }
        public class Tests { public void Test(Value value) { value.ShouldBeEquivalentTo(new { Id = 1 }); } }
        """;

    private static readonly string[] Steps = [TrackingNames.Calls, TrackingNames.Attributes, TrackingNames.Shapes, TrackingNames.Problems];

    [Fact]
    public void ACommentChangesNothing() =>
        ShouldChangeNothing(Edit(Code, Code + "\n// A comment"));

    [Fact]
    public void AnUnrelatedTypeChangesNothing() =>
        ShouldChangeNothing(Edit(Code, Code + "\npublic class Unrelated { public int Id { get; set; } }"));

    [Fact]
    public void AnotherCallThatComparesTheSameTypesDoesNotWriteThemAgain()
    {
        var result = Edit(Code, Code + "\npublic class More { public void Test(Value value) { value.ShouldBeEquivalentTo(new { Id = 2 }); } }");

        Reasons(result, TrackingNames.Calls).ShouldContain(IncrementalStepRunReason.New);
        Reasons(result, TrackingNames.Shapes).ShouldBe([IncrementalStepRunReason.Unchanged]);
        OutputReasons(result).ShouldContain(IncrementalStepRunReason.Cached);
    }

    [Fact]
    public void AProblemThatMovesToAnotherLineDoesNotWriteTheShapesAgain()
    {
        var result = Edit(Code, "\n" + Code);

        Reasons(result, TrackingNames.Problems).ShouldBe([IncrementalStepRunReason.Modified]);
        Reasons(result, TrackingNames.Shapes).ShouldBe([IncrementalStepRunReason.Unchanged]);
        result.Diagnostics.ShouldHaveSingleItem().Location.GetLineSpan().StartLinePosition.Line.ShouldBe(4);
    }

    [Fact]
    public void AnotherMemberWritesTheShapesAgain()
    {
        var result = Edit(Code, Code.Replace("int Id { get; set; }", "int Id { get; set; } public int Added { get; set; }"));

        Reasons(result, TrackingNames.Shapes).ShouldBe([IncrementalStepRunReason.Modified]);
        Reasons(result, TrackingNames.Problems).ShouldBe([IncrementalStepRunReason.Unchanged]);
        OutputReasons(result).ShouldNotContain(IncrementalStepRunReason.Cached);
        result.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString().ShouldContain("new Member(\"Added\"");
    }

    [Fact]
    public void RemovingTheLastCallRemovesTheCode() =>
        Edit(Code, "public class Value;").GeneratedSources.ShouldBeEmpty();

    // What a step returns is kept until the next edit. A symbol in it would keep a whole compilation, and never equal
    // the same symbol of the next one.
    [Fact]
    public void NoStepReturnsAnythingOfTheCompilation()
    {
        var result = Edit(Code, Code + "\n// A comment");
        foreach (var step in Steps)
        {
            var outputs = result.TrackedSteps[step].SelectMany(run => run.Outputs).Select(output => output.Value).ToList();
            outputs.ShouldNotBeEmpty();
            foreach (var output in outputs)
                Check(output, step, new(ReferenceEqualityComparer.Instance));
        }

        static void Check(object? value, string path, HashSet<object> seen)
        {
            if (value is null || value.GetType() is { IsPrimitive: true } or { IsEnum: true } || value is string || !seen.Add(value))
                return;

            (value is ISymbol or SyntaxNode or SyntaxTree or SemanticModel or Compilation or IOperation or Location)
                .ShouldBeFalse($"{path} is a {value.GetType()}");

            if (value is IEnumerable items)
            {
                foreach (var item in items)
                    Check(item, path + "[]", seen);
            }
            else
            {
                foreach (var field in value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    Check(field.GetValue(value), path + "." + field.Name, seen);
            }
        }
    }

    private static void ShouldChangeNothing(GeneratorRunResult result)
    {
        foreach (var step in Steps)
        {
            var reasons = Reasons(result, step);
            reasons.ShouldNotBeEmpty();
            reasons.ShouldAllBe(reason => reason == IncrementalStepRunReason.Unchanged || reason == IncrementalStepRunReason.Cached, step);
        }

        OutputReasons(result).ShouldContain(IncrementalStepRunReason.Cached);
    }

    private static List<IncrementalStepRunReason> Reasons(GeneratorRunResult result, string step) =>
        Reasons(result.TrackedSteps[step]);

    // One output writes the shapes. The other reports the problems, and always runs, as it needs the current syntax trees.
    private static List<IncrementalStepRunReason> OutputReasons(GeneratorRunResult result) =>
        Reasons(result.TrackedOutputSteps.SelectMany(step => step.Value));

    private static List<IncrementalStepRunReason> Reasons(IEnumerable<IncrementalGeneratorRunStep> runs) =>
        runs.SelectMany(run => run.Outputs).Select(output => output.Reason).ToList();

    /// <summary>Runs the generator over one version of the code and then the next, and returns the second result.</summary>
    private static GeneratorRunResult Edit(string before, string after)
    {
        var compilation = TestCompilation.Compile(before);
        var driver = TestCompilation.CreateDriver().RunGenerators(compilation, TestContext.Current.CancellationToken);
        var edited = compilation.ReplaceSyntaxTree(compilation.SyntaxTrees.Single(), TestCompilation.Parse(after));
        return driver.RunGenerators(edited, TestContext.Current.CancellationToken).GetRunResult().Results.Single();
    }
}
