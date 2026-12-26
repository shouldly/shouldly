using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Shouldly.Analyzers;

/// <summary>
/// SHLDLY1005: <c>names.ShouldContain("a", "b", "c")</c>, which only looks for <c>"a"</c>. The others are the custom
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
                && (argument.Value.ConstantValue.HasValue || !IsInCustomAssertion(call)))
                call.ReportAt(syntax.GetLocation(), call.Name, syntax.ToString());
        }
    }

    /// <summary>
    /// Whether the call is in a method that captures an expression itself, and so has one to pass on.
    /// </summary>
    private static bool IsInCustomAssertion(AssertionCall call)
    {
        var symbol = call.Model.GetEnclosingSymbol(call.Syntax.SpanStart, call.CancellationToken);
        for (; symbol is IMethodSymbol method; symbol = symbol.ContainingSymbol)
        {
            if (method.Parameters.Any(CapturesExpression))
                return true;
        }

        return false;
    }

    // By name, because the attribute is a polyfill of its own in each assembly built for netstandard2.0.
    private static bool CapturesExpression(IParameterSymbol parameter) =>
        parameter.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "CallerArgumentExpressionAttribute");
}
