using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace Shouldly.Analyzers;

/// <summary>
/// SHLDLY1001: <c>person?.Name.ShouldBe("Homer")</c>, which passes when <c>person</c> is null.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SkippedAssertionAnalyzer() : AssertionAnalyzer(Rules.SkippedByNullConditional)
{
    private protected override void Analyze(AssertionCall call)
    {
        if (!call.Method.IsExtensionMethod || AllowsNull(call.Operation))
            return;

        var accesses = NullConditionalChain.Around(call.Syntax);
        var skipping = accesses.Find(access => !IsNeverNull(access.Expression, call.Model, call.CancellationToken));
        if (skipping is null || ThrowsForNull(accesses[0]) || FollowsAnotherAssertion(call))
            return;

        var value = TextSpan.FromBounds(accesses[0].SpanStart, skipping.Expression.Span.End);
        var text = call.Syntax.SyntaxTree.GetText(call.CancellationToken).ToString(value);
        call.Report(call.Name, Regex.Replace(text, @"\s*\n\s*", ""));
    }

    /// <summary>
    /// Whether the compiler knows that a value isn't null, so that the <c>?.</c> after it is only redundant.
    /// </summary>
    /// <remarks>
    /// It also calls a value not null when it comes from code without nullable annotations, where it doesn't know.
    /// Such a value has no annotation. That doesn't apply to a <see cref="Nullable{T}"/>, which is always explicit.
    /// </remarks>
    internal static bool IsNeverNull(ExpressionSyntax value, SemanticModel model, CancellationToken cancellationToken)
    {
        var type = model.GetTypeInfo(value, cancellationToken);
        return type.Nullability.FlowState == NullableFlowState.NotNull
               && (type.Nullability.Annotation != NullableAnnotation.None || type.Type is { IsValueType: true });
    }

    /// <summary>
    /// Whether the assertion passes for null, and says so: it gives a null value the verdict that skipping it does.
    /// </summary>
    private static bool AllowsNull(IInvocationOperation assertion) => assertion.TargetMethod.Name switch
    {
        "ShouldBeNull" or "ShouldBeNullOrEmpty" or "ShouldBeNullOrWhiteSpace" => true,
        "ShouldBe" => assertion.Arguments.Any(argument =>
            argument.Parameter?.Name == "expected"
            && AssertionCall.Unconverted(argument.Value) is { ConstantValue: { HasValue: true, Value: null } }),
        _ => false
    };

    /// <summary>
    /// Whether null fails the test anyway: <c>person?.Name.ShouldNotBeNull() ?? throw new Exception()</c>.
    /// </summary>
    private static bool ThrowsForNull(ExpressionSyntax chain)
    {
        while (chain.Parent is ParenthesizedExpressionSyntax parenthesized)
            chain = parenthesized;
        return chain.Parent is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression, Right: ThrowExpressionSyntax };
    }

    /// <summary>
    /// Whether an assertion earlier in the chain is reported already, as in <c>a?.B.ShouldNotBeNull().C.ShouldBe(1)</c>.
    /// </summary>
    private static bool FollowsAnotherAssertion(AssertionCall call)
    {
        for (var earlier = NullConditionalChain.Receiver(call.Syntax); earlier != null; earlier = NullConditionalChain.Receiver(earlier))
        {
            if (earlier is InvocationExpressionSyntax
                && call.Model.GetOperation(earlier, call.CancellationToken) is IInvocationOperation { TargetMethod.IsExtensionMethod: true } invocation
                && call.Symbols.IsAssertion(invocation.TargetMethod)
                && !AllowsNull(invocation)
                && NullConditionalChain.Around((ExpressionSyntax)invocation.Syntax)
                    .Exists(access => !IsNeverNull(access.Expression, call.Model, call.CancellationToken)))
                return true;
        }

        return false;
    }
}
