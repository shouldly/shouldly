using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Shouldly.Analyzers;

/// <summary>
/// SHLDLY1006: <c>person.ShouldSatisfy([p => p.Name.Equals("Homer")])</c>, whose condition ignores what
/// <c>Equals</c> returns, and an async lambda passed as an <see cref="Action"/>, which returns before it is done.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConditionCannotFailAnalyzer() : AssertionAnalyzer(Rules.ConditionCannotFail)
{
    private protected override void Analyze(AssertionCall call)
    {
        // The definition's parameters: ShouldNotBeNull takes an Action when it is given one, but doesn't call it.
        if (!call.Method.OriginalDefinition.Parameters.Any(parameter => TakesVoidDelegate(parameter.Type)))
            return;

        // The conditions are what is left without these. A params argument has no syntax of its own to find them by.
        var others = call.Operation.Arguments
            .Where(argument => argument.Parameter is { } parameter && !TakesVoidDelegate(parameter.OriginalDefinition.Type))
            .Select(argument => argument.Syntax)
            .ToList();

        // Read from the syntax, because Roslyn 4.8 has no operation for a collection expression.
        foreach (var lambda in call.Syntax.ArgumentList.Arguments.Where(argument => !others.Contains(argument)).SelectMany(argument => LambdasOf(argument, call)))
        {
            if (call.Model.GetSymbolInfo(lambda, call.CancellationToken).Symbol is not IMethodSymbol { ReturnsVoid: true } symbol)
                continue;

            if (symbol.IsAsync)
            {
                call.ReportAt(lambda.AsyncKeyword.GetLocation(),
                    $"'{call.Name}' doesn't wait for an async condition, so it misses a failure after the first await. Do the awaiting before the assertion.");
            }
            else if (call.Name is "ShouldSatisfy" or "Satisfy" or "ShouldSatisfyAllConditions"
                     && OnlyStatement(lambda) is InvocationExpressionSyntax check
                     && call.Model.GetTypeInfo(check, call.CancellationToken).Type?.SpecialType == SpecialType.System_Boolean)
            {
                call.ReportAt(check.GetLocation(),
                    $"'{call.Name}' ignores the bool this condition returns. Add an assertion, such as ShouldBeTrue().");
            }
        }
    }

    private static bool TakesVoidDelegate(ITypeSymbol type) =>
        (type is IArrayTypeSymbol array ? array.ElementType : type) is INamedTypeSymbol { DelegateInvokeMethod.ReturnsVoid: true };

    /// <summary>
    /// The lambdas the argument is or lists, but not those that are given to something else inside it.
    /// </summary>
    private static IEnumerable<AnonymousFunctionExpressionSyntax> LambdasOf(ArgumentSyntax argument, AssertionCall call) =>
        argument.DescendantNodes(node => node switch
            {
                AnonymousFunctionExpressionSyntax or InvocationExpressionSyntax => false,
                // new Action(() => ...) is the lambda.
                BaseObjectCreationExpressionSyntax => call.Model.GetTypeInfo(node, call.CancellationToken).Type?.TypeKind == TypeKind.Delegate,
                _ => true
            })
            .OfType<AnonymousFunctionExpressionSyntax>();

    private static ExpressionSyntax? OnlyStatement(AnonymousFunctionExpressionSyntax lambda) =>
        lambda.ExpressionBody ?? (lambda.Block is { Statements: [ExpressionStatementSyntax statement] } ? statement.Expression : null);
}
