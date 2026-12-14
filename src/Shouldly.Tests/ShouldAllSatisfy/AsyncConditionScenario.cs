#if NET
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Shouldly.Tests.ShouldAllSatisfy;

/// <summary>
/// A condition that returns a task would run as <c>async void</c> if it bound to <c>Action&lt;T&gt;</c>: the assertion would return before the condition's own assertions ran, and pass whatever they found. So calling it is a compile error. This compiles each call against Shouldly with Roslyn to see what it binds to.
/// </summary>
public class AsyncConditionScenario
{
    public static TheoryData<LanguageVersion, string> AsyncConditions => Conditions(
        "async x => { await Task.Yield(); x.ShouldBe(9); }",
        "async x => await CheckAsync(x)",
        "async x => x.ShouldBe(9)",
        "x => CheckAsync(x)",
        "x => Task.FromResult(x)",
        "CheckAsync",
        "async x => { await Task.Yield(); }, \"Some additional context\"",
        // Also caught, though synchronous: a condition that can only throw converts to either delegate, and the one that returns a value wins.
        "x => throw new System.InvalidOperationException()");

    public static TheoryData<LanguageVersion, string> SynchronousConditions => Conditions(
        "x => x.ShouldBe(9)",
        "x => { x.ShouldBe(9); }",
        "x => seen.Add(x)",
        "Check",
        "x => { if (x > 1) throw new System.InvalidOperationException(); }",
        "x => x.ShouldBe(9), \"Some additional context\"");

    [Theory]
    [MemberData(nameof(AsyncConditions))]
    public void AConditionThatReturnsATaskDoesNotCompile(LanguageVersion languageVersion, string condition)
    {
        var error = Compile(languageVersion, condition).ShouldHaveSingleItem();

        error.Id.ShouldBe("CS0619");
        error.GetMessage().ShouldContain("ShouldAllSatisfy does not wait for a condition that returns a Task");
    }

    [Theory]
    [MemberData(nameof(SynchronousConditions))]
    public void ASynchronousConditionCompiles(LanguageVersion languageVersion, string condition) =>
        Compile(languageVersion, condition).ShouldBeEmpty();

    // C# 12 is the oldest version LangVersionCompatTests guards, and has no [OverloadResolutionPriority].
    private static TheoryData<LanguageVersion, string> Conditions(params string[] conditions) =>
        [.. from languageVersion in new[] { LanguageVersion.CSharp12, LanguageVersion.Latest }
            from condition in conditions
            select (languageVersion, condition)];

    private static IEnumerable<Diagnostic> Compile(LanguageVersion languageVersion, string condition)
    {
        var source = $$"""
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using Shouldly;

            static class Sample
            {
                static readonly HashSet<int> seen = new();
                static void Check(int x) { }
                static Task CheckAsync(int x) => Task.CompletedTask;
                static void Run() => new[] { 1, 2 }.ShouldAllSatisfy({{condition}});
            }
            """;

        // Everything the test itself runs against, Shouldly.dll among it.
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));

        return CSharpCompilation.Create("Sample",
                [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(languageVersion), cancellationToken: TestContext.Current.CancellationToken)],
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    }
}
#endif