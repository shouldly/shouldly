using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Shouldly.Equivalency.SourceGeneration.Tests;

/// <summary>What the generator generates, and says it can't, for a piece of code.</summary>
public class GeneratorTests
{
    [Fact]
    public void GeneratesTheShapesOfWhatACallMentions()
    {
        var code = Generate("""
            public class Order { public Customer Customer { get; set; } public Line[] Lines { get; set; } }
            public class Customer { public string Name; }
            public class Line { public int Quantity { get; set; } }
            public class NotMentioned { public int Id { get; set; } }
            public class Tests { public void Test(Order order) => order.ShouldBeEquivalentTo(new Order()); }
            """);

        code.ShouldContain("Registry.AddComplex(typeof(global::Order)");
        code.ShouldContain("Registry.AddComplex(typeof(global::Customer)");
        code.ShouldContain("Registry.AddComplex(typeof(global::Line)");
        code.ShouldNotContain("NotMentioned");
    }

    [Fact]
    public void GeneratesTheShapesOfWhatAnArgumentOrItsVariablesCreate()
    {
        var code = Generate("""
            public abstract class Shape;
            public class Circle : Shape { public int Radius { get; set; } }
            public class Square : Shape { public int Side { get; set; } }
            public class Triangle : Shape { public int Height { get; set; } }
            public class Tests
            {
                public void Test(Triangle triangle)
                {
                    object actual = new List<Shape> { new Circle(), triangle };
                    actual.ShouldBeEquivalentTo(new Shape[] { new Square() });
                }
            }
            """);

        code.ShouldContain("typeof(global::Circle)");
        code.ShouldContain("typeof(global::Square)");
        code.ShouldContain("typeof(global::Triangle)");
        code.ShouldNotContain("AddComplex(typeof(global::Shape)");
    }

    [Theory]
    [InlineData("Should.NotThrow(() => value?.ShouldBeEquivalentTo(new Value()));")]
    [InlineData("ObjectGraphTestExtensions.ShouldBeEquivalentTo(expected: new Value(), actual: null);")]
    [InlineData("((object)value).ShouldBeEquivalentTo(null, new EquivalencyOptions());")]
    public void FindsEveryFormOfTheCall(string call) =>
        Generate($$"""
            public class Value { public int Id { get; set; } }
            public class Tests { public void Test(Value value) { {{call}} } }
            """).ShouldContain("typeof(global::Value)");

    [Fact]
    public void GeneratesNothingWhenNothingAsksForIt()
    {
        var result = Run("""
            public class Value { public int Id { get; set; } public void ShouldBeEquivalentTo(Value other) { } }
            public class Tests { public void Test(Value value) => value.ShouldBeEquivalentTo(new Value()); }
            """);

        result.GeneratedTrees.ShouldBeEmpty();
        result.Diagnostics.ShouldBeEmpty();
    }

    // Module initializers came with C# 9. An older project goes on using reflection.
    [Fact]
    public void GeneratesNothingBeforeCSharp9() =>
        Run("""
            namespace Tests
            {
                public class Value { public int Id { get; set; } }
                public class Tests { public void Test(Value value) => value.ShouldBeEquivalentTo(new Value()); }
            }
            """, LanguageVersion.CSharp8).GeneratedTrees.ShouldBeEmpty();

    [Theory]
    [InlineData(
        "public class Tests { private class Secret; public void Test() { new { Value = new Secret() }.ShouldBeEquivalentTo(null); } }",
        "Make that type internal")]
    [InlineData(
        "public class Holder<T> { public T Value; public int Hidden { private get; set; } } public class Tests { static Holder<T> Hold<T>(T value) => new() { Value = value }; public void Test() { Hold(new { Id = 1 }).ShouldBeEquivalentTo(null); } }",
        "can't read its member 'Hidden'")]
    [InlineData("[assembly: GenerateEquivalencyShape(typeof(List<>))]", "it has type parameters")]
    [InlineData("[GenerateEquivalencyShape] public class Generic<T>;", "it has type parameters")]
    [InlineData("[GenerateEquivalencyShape] public abstract class Shape;", "no value is of this type itself")]
    [InlineData("[assembly: GenerateEquivalencyShape(typeof(IDisposable))]", "no value is of this type itself")]
    public void SaysWhenItCannotGenerateAShape(string code, string reason)
    {
        var diagnostic = Run(code).Diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("SHLDLY2001");
        diagnostic.GetMessage().ShouldContain(reason);
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.ShouldBe(TestCompilation.Usings.Split('\n').Length - 1);
    }

    [Fact]
    public void GeneratedCodeCompilesForATupleOfAPrivateType() =>
        Generate("""
            public class Tests
            {
                private class Secret { public int Id { get; set; } }
                public void Test() => (1, new Secret()).ShouldBeEquivalentTo(new List<(int, Secret)>());
            }
            """).ShouldContain("GetField(\"Item2\", Declared)");

    // A user's namespaces and members must not change what the generated code means.
    [Fact]
    public void GeneratedCodeCompilesWhateverTheNamesAroundIt() =>
        Generate("""
            namespace Shouldly.Equivalency.Generated.System { public class Type; public class Func; }
            namespace My.System
            {
                public class String { public int Traits { get; set; } }
                public class Registry { public String Member { get; set; } public global::System.String o { get; set; } }
                public class Tests { public void Test(Registry value) => value.ShouldBeEquivalentTo(new Registry()); }
            }
            """).ShouldContain("global::My.System.Registry");

    /// <summary>Generates for code that compiles, and checks that it still does.</summary>
    private static GeneratorDriverRunResult Run(string code, LanguageVersion version = LanguageVersion.CSharp14)
    {
        var options = new CSharpParseOptions(version);
        var driver = TestCompilation.CreateDriver(options)
            .RunGeneratorsAndUpdateCompilation(TestCompilation.Compile(code, options), out var generated, out _, TestContext.Current.CancellationToken);
        generated.ShouldHaveNoErrors();
        return driver.GetRunResult();
    }

    private static string Generate(string code) =>
        Run(code).GeneratedTrees.ShouldHaveSingleItem().ToString();
}
