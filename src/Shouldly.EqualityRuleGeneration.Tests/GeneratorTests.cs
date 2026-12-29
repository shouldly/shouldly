using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Shouldly.EqualityRuleGeneration.Tests;

public class GeneratorTests
{
    private const string Library = "namespace Library { public class Node : System.IEquatable<Node> { public static bool DeepEquals(Node a, Node b) => true; public bool Equals(Node other) => true; } }";

    private static readonly string[] Platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);

    [Fact]
    public void RegistersAMethodOfTheTypeItself()
    {
        var result = Run("Library.Node=DeepEquals", Library);

        Generated(result).ShouldContain("AddDefault<global::Library.Node>(global::Library.Node.DeepEquals);");
        Generated(result).ShouldNotContain("class ModuleInitializerAttribute");
        result.Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void RegistersAMethodOfAnotherType() =>
        Generated(Run("Library.Node=Mine.Rules.Same", Library + "namespace Mine { static class Rules { internal static bool Same(object a, object b) => true; } }"))
            .ShouldContain("AddDefault<global::Library.Node>(global::Mine.Rules.Same);");

    [Fact]
    public void RegistersANestedTypeAndAStruct()
    {
        var code = Generated(Run("Outer+Inner=Same|Point=Same",
            """
            class Outer { internal struct Inner { internal static bool Same(Inner a, Inner b) => true; } }
            struct Point { internal static bool Same(Point a, Point b) => true; }
            """));

        code.ShouldContain("AddDefault<global::Outer.Inner>(global::Outer.Inner.Same);");
        code.ShouldContain("AddDefault<global::Point>(global::Point.Same);");
    }

    [Theory]
    [InlineData("public static bool Same(object a, object b) => true; public static bool Same(Library.Node a, Library.Node b) => true;")]
    [InlineData("public static bool Same(object a, object b) => true; public static bool Same(System.IEquatable<Library.Node> a, object b) => true;")]
    [InlineData("public static bool Same(dynamic a, dynamic b) => true;")]
    [InlineData("public static bool Same<T>(T a, T b) => true;")]
    [InlineData("[System.Obsolete] public static bool Same(Library.Node a, Library.Node b) => true;")]
    [InlineData("[System.Diagnostics.CodeAnalysis.Experimental(\"X\")] public static bool Same(Library.Node a, Library.Node b) => true;")]
    public void RegistersAnyMethodTheCompilerAccepts(string methods) =>
        Generated(Run("Library.Node=Rules.Same", Library + "public class Rules { " + methods + " }"))
            .ShouldContain("global::Rules.Same");

    // Only the name of an obsolete type itself is an error.
    [Fact]
    public void RegistersAMethodOfATypeNestedInAnObsoleteOne() =>
        Generated(Run("Library.Node=Gone+Inner.Same", Library +
            """[System.Obsolete("Gone", true)] public class Gone { public class Inner { public static bool Same(Library.Node a, Library.Node b) => true; } }"""))
            .ShouldContain("global::Gone.Inner.Same");

    // The type a method takes can be one that this project can't name.
    [Fact]
    public void RegistersAMethodThatTakesATypeReferencedOnlyUnderAnAlias()
    {
        var root = Compile("namespace Base { public class Root { } }", assemblyName: "Base");
        var node = Compile(
            "namespace Library { public class Node : Base.Root { } public static class Rules { public static bool Same(Base.Root a, Base.Root b) => true; } }",
            references: [.. Net(), root.ToMetadataReference()], assemblyName: "Library");

        Generated(Run("Library.Node=Library.Rules.Same", "", references: [.. Net(), node.ToMetadataReference(), root.ToMetadataReference(aliases: ["Hidden"])]))
            .ShouldContain("global::Library.Rules.Same");
    }

    [Fact]
    public void TheLastItemForATypeWins()
    {
        var code = Generated(Run("Library.Node=DeepEquals|Library.Node=Rules.Same",
            Library + "static class Rules { internal static bool Same(Library.Node a, Library.Node b) => true; }"));

        code.ShouldContain("global::Rules.Same");
        code.ShouldNotContain("DeepEquals");
    }

    [Theory]
    [InlineData("")]
    [InlineData("|")]
    [InlineData("Not.Referenced=DeepEquals")]
    public void GeneratesNothingWithoutATypeTheProjectHas(string items)
    {
        var result = Run(items, Library);

        result.GeneratedSources.ShouldBeEmpty();
        result.Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Library.Node=", "the item has no Method")]
    [InlineData("Library.Node", "the item has no Method")]
    [InlineData("Library.Node=Not.There.Same", "there is no type 'Not.There'")]
    [InlineData("Library.Node=Same(a, b)", "'Same(a, b)' isn't the name of a method")]
    [InlineData("Holder`1=Same", "the type is generic")]
    [InlineData("Library.Node=Holder`1.Same", "'Holder<T>' is generic")]
    [InlineData("Library.Node=Missing", "'Node' does not contain a definition for 'Missing'")]
    [InlineData("Library.Node=Odd.Instance", "An object reference is required")]
    [InlineData("Library.Node=Odd.Hidden", "inaccessible due to its protection level")]
    [InlineData("Library.Node=Odd.WrongReturn", "has the wrong return type")]
    [InlineData("Library.Node=Odd.WrongParameters", "cannot convert from 'method group'")]
    [InlineData("Library.Node=Odd.ByReference", "cannot convert from 'method group'")]
    [InlineData("Library.Node=Odd.Ambiguous", "The call is ambiguous")]
    [InlineData("Library.Node=Odd.Banned", "is obsolete: 'Gone'")]
    [InlineData("Library.Node=IOdd.Abstract", "static virtual or abstract interface member")]
    [InlineData("Library.Node=IOdd.Virtual", "static virtual or abstract interface member")]
    [InlineData("Odd+Private=Same", "inaccessible due to its protection level")]
    [InlineData("System.Math=Max", "static types cannot be used as type arguments")]
    public void ReportsAnItemItCannotRegister(string item, string reason)
    {
        var result = Run(item, Library +
            """
            class Holder<T> { public static bool Same(Library.Node a, Library.Node b) => true; }
            interface IOdd
            {
                static abstract bool Abstract(Library.Node a, Library.Node b);
                static virtual bool Virtual(Library.Node a, Library.Node b) => true;
            }
            class Odd
            {
                public bool Instance(Library.Node a, Library.Node b) => true;
                private static bool Hidden(Library.Node a, Library.Node b) => true;
                public static int WrongReturn(Library.Node a, Library.Node b) => 0;
                public static bool WrongParameters(Library.Node a, string b) => true;
                public static bool Ambiguous(Library.Node a, object b) => true;
                public static bool Ambiguous(object a, Library.Node b) => true;
                [System.Obsolete("Gone", true)] public static bool Banned(Library.Node a, Library.Node b) => true;
                public static bool ByReference(ref Library.Node a, ref Library.Node b) => true;
                private class Private { public static bool Same(Private a, Private b) => true; }
            }
            """);

        var problem = result.Diagnostics.ShouldHaveSingleItem();
        problem.Id.ShouldBe("SHLDLY3001");
        problem.GetMessage().ShouldContain(reason);
        result.GeneratedSources.ShouldBeEmpty();
    }

    [Fact]
    public void AProblemWithOneItemLeavesTheOthers()
    {
        var result = Run("First=Missing|Library.Node=DeepEquals|Third=Missing", Library + "class First { } class Third { }");

        Generated(result).ShouldContain("Library.Node.DeepEquals");
        Generated(result).ShouldNotContain("Missing");
        result.Diagnostics.Select(problem => problem.GetMessage()).ShouldBe([
            "The ShouldlyEqualityRule item for 'First' can't be registered: 'First' does not contain a definition for 'Missing'",
            "The ShouldlyEqualityRule item for 'Third' can't be registered: 'Third' does not contain a definition for 'Missing'"
        ], ignoreOrder: true);
    }

    // .NET Framework has no ModuleInitializerAttribute. netstandard2.0's reference assembly stands in for it here.
    [Fact]
    public void DeclaresTheAttributeWhereThereIsNone() =>
        Generated(Run("Library.Node=DeepEquals", Library, references: NetStandard()))
            .ShouldContain("file sealed class ModuleInitializerAttribute");

    // As a package such as PolySharp does, in a file that this generator can't see.
    [Fact]
    public void DeclaresTheAttributeBesideOneThatAnotherGeneratorAdds()
    {
        var compilation = Compile(Library, LanguageVersion.CSharp11, NetStandard());
        Drive(compilation, "Library.Node=DeepEquals", LanguageVersion.CSharp11)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, TestContext.Current.CancellationToken);

        ShouldHaveNoErrors(output.AddSyntaxTrees(CSharpSyntaxTree.ParseText(
            "namespace System.Runtime.CompilerServices { internal sealed class ModuleInitializerAttribute : Attribute { } }",
            new(LanguageVersion.CSharp11), cancellationToken: TestContext.Current.CancellationToken)));
    }

    // Neither can be used by its name alone.
    [Fact]
    public void DeclaresTheAttributeWhenItIsHiddenOrAmbiguous()
    {
        const string Attribute = "namespace System.Runtime.CompilerServices { public sealed class ModuleInitializerAttribute : Attribute { } }";
        var framework = NetStandard();
        var one = Compile(Attribute, references: framework, assemblyName: "One");
        var two = Compile(Attribute, references: framework, assemblyName: "Two");

        MetadataReference[] hidden = [.. framework, one.ToMetadataReference(aliases: ["Hidden"])];
        MetadataReference[] single = [.. framework, one.ToMetadataReference()];
        MetadataReference[] ambiguous = [.. single, two.ToMetadataReference()];

        Generated(Run("Library.Node=DeepEquals", Library, references: hidden)).ShouldContain("file sealed class ModuleInitializerAttribute");
        Generated(Run("Library.Node=DeepEquals", Library, references: single)).ShouldNotContain("file sealed class ModuleInitializerAttribute");
        Generated(Run("Library.Node=DeepEquals", Library, references: ambiguous)).ShouldContain("file sealed class ModuleInitializerAttribute");
        Generated(Run("Library.Node=DeepEquals", Library + Attribute, references: ambiguous)).ShouldNotContain("file sealed class ModuleInitializerAttribute");
        Run("Library.Node=DeepEquals", Library, LanguageVersion.CSharp10, ambiguous).GeneratedSources.ShouldBeEmpty();
    }

    // It is internal to a library that shares its internals, say, and isn't the one that .NET has.
    [Theory]
    [InlineData("[AttributeUsage(AttributeTargets.Class)] public sealed class ModuleInitializerAttribute : Attribute { }", "is not valid on this declaration type")]
    [InlineData("public sealed class ModuleInitializerAttribute : Attribute { public ModuleInitializerAttribute(string reason) { } }", "no argument given")]
    public void ReportsEveryItemWhenTheAttributeCannotBeUsed(string attribute, string reason)
    {
        var library = Compile("namespace System.Runtime.CompilerServices { " + attribute + " }", references: NetStandard(), assemblyName: "Library");

        var result = Run("Library.Node=DeepEquals|Other=Same", Library + "class Other { public static bool Same(Other a, Other b) => true; }",
            references: [.. NetStandard(), library.ToMetadataReference()]);

        result.GeneratedSources.ShouldBeEmpty();
        result.Diagnostics.Length.ShouldBe(2);
        result.Diagnostics.ShouldAllBe(problem => problem.Id == "SHLDLY3001" && problem.GetMessage().Contains(reason));
    }

    // The compiler reports a type that clashes with a namespace in the file of the type, not in the generated one.
    [Fact]
    public void RegistersInAProjectWithItsOwnTypeInTheShouldlyNamespace() =>
        Generated(Run("Library.Node=DeepEquals", Library + "namespace Shouldly { class Generated { } }"))
            .ShouldContain("Library.Node.DeepEquals");

    [Theory]
    [InlineData("class ShouldlyGeneratedEqualityRules { }", "already contains a definition for 'ShouldlyGeneratedEqualityRules'")]
    [InlineData("class Shouldly { }", "'Shouldly' does not contain a definition for 'EqualityRuleRegistry'")]
    public void ReportsAnItemWhenTheProjectHasATypeThatClashes(string code, string reason)
    {
        var result = Run("Library.Node=DeepEquals", Library + code);

        result.GeneratedSources.ShouldBeEmpty();
        result.Diagnostics.ShouldHaveSingleItem().GetMessage().ShouldContain(reason);
    }

    [Theory]
    [InlineData(LanguageVersion.CSharp7_3, true, false)]
    [InlineData(LanguageVersion.CSharp10, true, false)]
    [InlineData(LanguageVersion.CSharp11, true, true)]
    [InlineData(LanguageVersion.CSharp8, false, false)]
    [InlineData(LanguageVersion.CSharp9, false, true)]
    public void GeneratesOnlyWhatTheLanguageVersionAllows(LanguageVersion version, bool withoutAttribute, bool generates) =>
        Run("Library.Node=DeepEquals", Library, version, withoutAttribute ? NetStandard() : null)
            .GeneratedSources.Length.ShouldBe(generates ? 1 : 0);

    // The generated code couldn't name the type.
    [Fact]
    public void SkipsALibraryReferencedOnlyUnderAnAlias()
    {
        var library = Compile(Library, assemblyName: "Library").ToMetadataReference(aliases: ["Hidden"]);

        Run("Library.Node=DeepEquals", "", references: [.. Net(), library]).GeneratedSources.ShouldBeEmpty();
    }

    [Fact]
    public void AnUnrelatedEditDoesNotWriteTheCodeAgain()
    {
        var compilation = Compile(Library);
        var driver = Drive(compilation, "Library.Node=DeepEquals", LanguageVersion.CSharp14)
            .RunGenerators(compilation, TestContext.Current.CancellationToken);
        var edited = compilation.AddSyntaxTrees(Parse("class Unrelated { }", LanguageVersion.CSharp14));

        var result = driver.RunGenerators(edited, TestContext.Current.CancellationToken).GetRunResult().Results.Single();

        result.TrackedSteps[EqualityRuleGenerator.ModelStep].Single().Outputs.Single().Reason.ShouldBe(IncrementalStepRunReason.Unchanged);
        result.TrackedOutputSteps.SelectMany(step => step.Value).SelectMany(step => step.Outputs).ShouldAllBe(output => output.Reason == IncrementalStepRunReason.Cached);
    }

    private static string Generated(GeneratorRunResult result) =>
        result.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();

    /// <summary>Runs the generator over code, and checks that the code it adds compiles.</summary>
    private static GeneratorRunResult Run(string items, string code, LanguageVersion version = LanguageVersion.CSharp14, MetadataReference[]? references = null)
    {
        var compilation = Compile(code, version, references);
        var driver = Drive(compilation, items, version)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, TestContext.Current.CancellationToken);
        ShouldHaveNoErrors(output);
        return driver.GetRunResult().Results.Single();
    }

    private static CSharpCompilation Compile(string code, LanguageVersion version = LanguageVersion.CSharp14, MetadataReference[]? references = null, string assemblyName = "Tests")
    {
        var compilation = CSharpCompilation.Create(assemblyName, [Parse(code, version)], references ?? Net(), new(OutputKind.DynamicallyLinkedLibrary));
        ShouldHaveNoErrors(compilation);
        return compilation;
    }

    private static SyntaxTree Parse(string code, LanguageVersion version) =>
        CSharpSyntaxTree.ParseText(code, new(version), cancellationToken: TestContext.Current.CancellationToken);

    private static GeneratorDriver Drive(Compilation compilation, string items, LanguageVersion version) =>
        CSharpGeneratorDriver.Create(
            [new EqualityRuleGenerator().AsSourceGenerator()],
            parseOptions: new(version),
            optionsProvider: new Options(items),
            driverOptions: new(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    private static MetadataReference[] Net() =>
        [.. Platform.Where(path => Path.GetFileName(path) is var name && (name.StartsWith("System.", StringComparison.Ordinal) || name == "Shouldly.dll")).Select(Reference)];

    // Stand-ins for Shouldly and a .NET that has no ModuleInitializerAttribute.
    private static MetadataReference[] NetStandard()
    {
        const string Core =
            """
            namespace System
            {
                public class Object { } public class String { } public abstract class ValueType { } public struct Void { } public struct Boolean { } public struct Int32 { } public struct IntPtr { }
                public abstract class Enum : ValueType { } public abstract class Delegate { } public abstract class MulticastDelegate : Delegate { }
                public class Attribute { } public class Exception { } public enum AttributeTargets { Class = 4, Method = 64 }
                public class AttributeUsageAttribute : Attribute { public AttributeUsageAttribute(AttributeTargets on) { } public bool Inherited { get; set; } }
                public interface IEquatable<T> { bool Equals(T other); } public delegate void Action(); public delegate R Func<in A, in B, out R>(A a, B b);
            }
            namespace System.CodeDom.Compiler { public class GeneratedCodeAttribute : Attribute { public GeneratedCodeAttribute(string tool, string version) { } } }
            namespace System.Diagnostics.CodeAnalysis { public class ExcludeFromCodeCoverageAttribute : Attribute { } }
            namespace Shouldly { public static class EqualityRuleRegistry { public static void AddDefault<T>(System.Func<T, T, bool> equal) { } } }
            """;
        return [Compile(Core, references: [], assemblyName: "Core").ToMetadataReference()];
    }

    private static MetadataReference Reference(string path) => MetadataReference.CreateFromFile(path);

    private static void ShouldHaveNoErrors(Compilation compilation) =>
        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.ToString())
            .ShouldBeEmpty();

    private sealed class Options(string items) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Global(items);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

        private sealed class Global(string items) : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
            {
                value = key == "build_property._ShouldlyEqualityRules" ? items : null;
                return value is not null;
            }
        }
    }
}
