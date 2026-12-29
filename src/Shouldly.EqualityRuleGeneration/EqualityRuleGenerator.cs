using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Shouldly.EqualityRuleGeneration;

/// <summary>
/// Registers the equality rules that a project's <c>ShouldlyEqualityRule</c> items name, for the types it can see. The
/// items come from <c>Shouldly.props</c>, the project itself, and any package that adds its own.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class EqualityRuleGenerator : IIncrementalGenerator
{
    /// <summary>The name that tests find the step that makes the model by.</summary>
    internal const string ModelStep = "Model";

    private static readonly DiagnosticDescriptor CannotRegister = new(
        "SHLDLY3001",
        "A ShouldlyEqualityRule item can't be registered",
        "The ShouldlyEqualityRule item for '{0}' can't be registered: {1}",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://docs.shouldly.org/documentation/analyzers/shldly3001",
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var items = context.AnalyzerConfigOptionsProvider.Select(static (options, _) =>
            options.GlobalOptions.TryGetValue("build_property._ShouldlyEqualityRules", out var value) ? value : "");

        var model = context.CompilationProvider.Combine(items)
            .Select(static (source, cancellationToken) => EqualityRuleReader.Read(source.Right, source.Left, cancellationToken))
            .WithTrackingName(ModelStep);

        context.RegisterSourceOutput(model, static (output, model) =>
        {
            foreach (var problem in model.Problems)
                output.ReportDiagnostic(Diagnostic.Create(CannotRegister, Location.None, problem.Type, problem.Reason));

            if (model.Rules.Count > 0)
                output.AddSource("EqualityRules.g.cs", SourceText.From(EqualityRuleWriter.Write(model), Encoding.UTF8));
        });
    }
}
