using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Shouldly.Equivalency;

namespace Shouldly.SourceGeneration.Tests;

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

    // An alias is what tells two versions of an assembly apart, and generated code has no extern alias directive.
    [Fact]
    public void GeneratedCodeCompilesForATypeBehindAnExternAlias()
    {
        var library = TestCompilation.Compile("namespace Vendor { public class Model { public int Id { get; set; } } }", assemblyName: "Library");
        var compilation = TestCompilation.Compile(
            "public class Tests { public void Test(Aliased::Vendor.Model model) => model.ShouldBeEquivalentTo(new { Model = model }); }",
            usings: "extern alias Aliased;\n" + TestCompilation.Usings,
            references: library.ToMetadataReference(["Aliased"]));

        Run(compilation).GeneratedTrees.ShouldHaveSingleItem().ToString().ShouldContain("GetType(\"Vendor.Model, Library\", true)");
    }

    // An assembly can be replaced by another version after the code is compiled. A module initializer that throws would
    // take every test in the assembly with it.
    [Fact]
    public void AShapeThatCannotBeRegisteredLeavesTheOthers()
    {
        const string model = "namespace Vendor { public class Model { public int Hidden { private get; set; } } public class Other { public int Id { get; set; } } }";
        var before = TestCompilation.Compile(model, assemblyName: "Replaced");
        var after = TestCompilation.Compile(model.Replace("int Hidden", "int Renamed"), assemblyName: "Replaced");
        var tests = TestCompilation.Compile(
            "public class Tests { public void Test(Vendor.Model model, Vendor.Other other) { model.ShouldBeEquivalentTo(model); other.ShouldBeEquivalentTo(other); } }",
            references: before.ToMetadataReference(),
            assemblyName: "TestsOfReplaced");
        Run(tests, out var generated);

        var context = new AssemblyLoadContext(nameof(AShapeThatCannotBeRegisteredLeavesTheOthers), isCollectible: true);
        var loaded = Load(after);
        RuntimeHelpers.RunModuleConstructor(Load(generated).ManifestModule.ModuleHandle);

        RegisteredShapeProvider.Instance.GetRegisteredShape(loaded.GetType("Vendor.Other", throwOnError: true)!).ShouldNotBeNull();
        RegisteredShapeProvider.Instance.GetRegisteredShape(loaded.GetType("Vendor.Model", throwOnError: true)!).ShouldBeNull();

        Assembly Load(Compilation compilation)
        {
            using var stream = new MemoryStream();
            compilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken).Success.ShouldBeTrue();
            stream.Position = 0;
            return context.LoadFromStream(stream);
        }
    }

    [Theory]
    [InlineData("public class Node<T> { public Node<List<T>> Next => null; }", "Node<int>")]
    [InlineData("public class Node<T> { public class Inner { public Node<List<T>>.Inner Next => null; } }", "Node<int>.Inner")]
    public void StopsAtEverDeeperTypes(string code, string type) =>
        Generate($$"""{{code}} public class Tests { public void Test({{type}} value) => value.ShouldBeEquivalentTo(value); }""")
            .ShouldContain("TryRegister(Shape7);");

    // The documentation says so.
    [Theory]
    [InlineData(8, true)]
    [InlineData(9, false)]
    public void StopsAtAMemberOfMoreThanEightGenericTypesInsideOneAnother(int depth, bool isGenerated)
    {
        var code = Generate($$"""
            public class Box<T> { public T Value { get; set; } }
            public class Holder { public {{Boxed("int")}} Value { get; set; } }
            public class Tests { public void Test(Holder holder) => holder.ShouldBeEquivalentTo(holder); }
            """);
        code.Contains($"AddComplex(typeof({Boxed("global::System.Int32", "global::")})").ShouldBe(isGenerated);

        string Boxed(string type, string prefix = "") =>
            string.Concat(Enumerable.Repeat(prefix + "Box<", depth)) + type + new string('>', depth);
    }

    [Fact]
    public void GeneratesAShapeForADeepTypeThatIsAskedFor() =>
        Generate("""
            [assembly: GenerateEquivalencyShape(typeof(Box<Box<Box<Box<Box<Box<Box<Box<Box<Box<Item>>>>>>>>>>))]
            public class Box<T> { public T Value { get; set; } }
            public class Item { public int Id { get; set; } }
            """).ShouldContain("AddComplex(typeof(global::Item)");

    // Unlike other interfaces and abstract classes, these stand for values whose own types are internal to .NET.
    [Theory]
    [InlineData("System.Linq.IGrouping<string, int>", "AddSequence(typeof(global::System.Linq.IGrouping<global::System.String, global::System.Int32>)")]
    [InlineData("System.Text.Encoding", "AddLeaf(typeof(global::System.Text.Encoding)")]
    public void GeneratesAShapeForATypeThatStandsForOthersWhenAskedTo(string type, string expected)
    {
        var result = Run($"[assembly: GenerateEquivalencyShape(typeof({type}))]");
        result.Diagnostics.ShouldBeEmpty();
        result.GeneratedTrees.ShouldHaveSingleItem().ToString().ShouldContain(expected);
    }

    [Fact]
    public void WarnsOfATypeThatIsOnlySometimesIncidental() =>
        Run("""
            public class Tests
            {
                private class Secret;
                public void Test()
                {
                    object[] actual = new[] { new { Value = new Secret() } };
                    var expected = new[] { new { Value = new Secret() } };
                    actual.ShouldBeEquivalentTo(expected);
                }
            }
            """).Diagnostics.ShouldHaveSingleItem().Id.ShouldBe("SHLDLY2001");

    [Fact]
    public void AWarningCanBeSuppressedWhereItIs() =>
        Run("#pragma warning disable SHLDLY2001\n[assembly: GenerateEquivalencyShape(typeof(IDisposable))]").Diagnostics
            .ShouldAllBe(diagnostic => diagnostic.IsSuppressed);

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
    private static GeneratorDriverRunResult Run(string code, LanguageVersion version = LanguageVersion.CSharp14) =>
        Run(TestCompilation.Compile(code, new(version)));

    private static GeneratorDriverRunResult Run(CSharpCompilation compilation) => Run(compilation, out _);

    private static GeneratorDriverRunResult Run(CSharpCompilation compilation, out Compilation generated)
    {
        // Finding types that never end would otherwise take the test run with it.
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancellation.CancelAfter(TimeSpan.FromSeconds(30));

        var driver = TestCompilation.CreateDriver((CSharpParseOptions)compilation.SyntaxTrees[0].Options)
            .RunGeneratorsAndUpdateCompilation(compilation, out generated, out _, cancellation.Token);
        generated.ShouldHaveNoErrors();
        return driver.GetRunResult();
    }

    private static string Generate(string code) =>
        Run(code).GeneratedTrees.ShouldHaveSingleItem().ToString();
}
