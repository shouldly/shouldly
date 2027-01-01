using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Shouldly.Analyzers;

/// <summary>
/// SHLDLY1005: <c>names.ShouldContain("a", "b", "c")</c>, which only looks for <c>"a"</c>. The others are the custom
/// message, and the parameter that captures the text of the value under test. With a predicate, a further parameter
/// captures the text of that.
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
                && CapturedParameter(parameter) is { } captured
                && argument.Value.ConstantValue is not { HasValue: true, Value: null }
                && (argument.Value.ConstantValue.HasValue || !IsInCustomAssertion(call)))
                call.ReportAt(syntax.GetLocation(), call.Name, syntax.ToString(),
                    captured == "elementPredicate" ? "the text of the condition" : "the name of the value under test");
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

    private static bool CapturesExpression(IParameterSymbol parameter) => CapturedParameter(parameter) is not null;

    // By name, because the attribute is a polyfill of its own in each assembly built for netstandard2.0.
    private static string? CapturedParameter(IParameterSymbol parameter) =>
        parameter.GetAttributes()
            .Where(attribute => attribute.AttributeClass?.Name == "CallerArgumentExpressionAttribute")
            .Select(attribute => attribute.ConstructorArguments.FirstOrDefault().Value as string)
            .FirstOrDefault();
}
