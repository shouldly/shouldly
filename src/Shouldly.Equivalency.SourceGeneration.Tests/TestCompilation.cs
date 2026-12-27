using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Shouldly.Equivalency.SourceGeneration.Tests;

/// <summary>Compiles pieces of code against .NET and Shouldly, for the generator to run over.</summary>
internal static class TestCompilation
{
    public const string Usings = "using System;\nusing System.Collections.Generic;\nusing Shouldly;\n";

    public static readonly CSharpParseOptions Options = new(LanguageVersion.CSharp14);

    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Where(path => Path.GetFileName(path) is var name && (name.StartsWith("System.", StringComparison.Ordinal) || name is "Shouldly.dll"))
        .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
        .ToArray();

    /// <summary>Compiles code that is expected to have no errors.</summary>
    public static CSharpCompilation Compile(
        string code,
        CSharpParseOptions? options = null,
        string usings = Usings,
        string assemblyName = "Tests",
        params MetadataReference[] references)
    {
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [Parse(code, options, usings)],
            [.. References, .. references],
            new(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        compilation.ShouldHaveNoErrors();
        return compilation;
    }

    public static SyntaxTree Parse(string code, CSharpParseOptions? options = null, string usings = Usings) =>
        CSharpSyntaxTree.ParseText(usings + code, options ?? Options, cancellationToken: TestContext.Current.CancellationToken);

    public static GeneratorDriver CreateDriver(CSharpParseOptions? options = null) =>
        CSharpGeneratorDriver.Create(
            [new EquivalencyShapeGenerator().AsSourceGenerator()],
            parseOptions: options ?? Options,
            driverOptions: new(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    public static void ShouldHaveNoErrors(this Compilation compilation) =>
        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.ToString())
            .ShouldBeEmpty();

    /// <summary>Compares generated code, whose lines end the same way everywhere, with a string whose lines end as this file's do.</summary>
    public static void ShouldBeCode(this string code, string expected) =>
        code.ShouldBe(expected.ReplaceLineEndings("\n"));
}
