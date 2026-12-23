using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Shouldly.Analyzers;

/// <summary>
/// SHLDLY0006: <c>names.ShouldContain("a", "b", "c")</c>, which only looks for <c>"a"</c>. The others are the custom
/// message, and the parameter that captures the text of the value under test.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StrayArgumentAnalyzer() : AssertionAnalyzer(Rules.StrayArgument)
{
    private protected override void Analyze(AssertionCall call)
    {
        foreach (var argument in call.Operation.Arguments)
        {
            // An argument passed by name is meant for the parameter.
            if (argument is { ArgumentKind: ArgumentKind.Explicit, Syntax: ArgumentSyntax { NameColon: null } syntax, Parameter: { } parameter }
                && CapturesExpression(parameter)
                && argument.Value.ConstantValue is not { HasValue: true, Value: null }
                && !ForwardsExpression(argument.Value))
                call.ReportAt(syntax.GetLocation(), call.Name, syntax.ToString());
        }
    }

    /// <summary>
    /// Whether a custom assertion is passing on the expression it captured itself.
    /// </summary>
    private static bool ForwardsExpression(IOperation value) =>
        value.DescendantsAndSelf().Any(operation => operation is IParameterReferenceOperation reference && CapturesExpression(reference.Parameter));

    // By name, because the attribute is a polyfill of its own in each assembly built for netstandard2.0.
    private static bool CapturesExpression(IParameterSymbol parameter) =>
        parameter.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "CallerArgumentExpressionAttribute");
}
