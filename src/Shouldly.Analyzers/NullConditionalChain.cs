using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Shouldly.Analyzers;

/// <summary>
/// The <c>?.</c>s that decide whether a call runs: in <c>a?.B?.C.ShouldBe(1)</c>, both of them.
/// </summary>
internal static class NullConditionalChain
{
    /// <summary>
    /// The null-conditional accesses that skip a call when their value is null, outermost first, which is also the
    /// order they are written in. An access the call isn't part of the chain of, such as one it is an argument to,
    /// isn't included, and neither is one that parentheses close off.
    /// </summary>
    public static List<ConditionalAccessExpressionSyntax> Around(ExpressionSyntax call)
    {
        var accesses = new List<ConditionalAccessExpressionSyntax>();
        for (SyntaxNode node = call; node.Parent is { } parent; node = parent)
        {
            if (parent is ConditionalAccessExpressionSyntax access && access.WhenNotNull == node)
                accesses.Insert(0, access);
            else if (parent is not ExpressionSyntax expression || Receiver(expression) != node)
                break;
        }

        return accesses;
    }

    /// <summary>
    /// The expression that the last step of a chain is applied to: <c>a.B</c> in <c>a.B.C</c>, and <c>a.B</c> in
    /// <c>a.B()</c>. Null at the start of a chain, and at the start of the part of one that follows a <c>?</c>.
    /// </summary>
    public static ExpressionSyntax? Receiver(ExpressionSyntax expression) => expression switch
    {
        MemberAccessExpressionSyntax access => access.Expression,
        InvocationExpressionSyntax invocation => invocation.Expression,
        ElementAccessExpressionSyntax element => element.Expression,
        PostfixUnaryExpressionSyntax postfix => postfix.Operand,
        ConditionalAccessExpressionSyntax access => access.Expression,
        _ => null
    };
}
