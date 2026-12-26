using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace Shouldly.Analyzers;

/// <summary>
/// One call to an assertion, and where to report on it.
/// </summary>
internal sealed class AssertionCall(
    OperationAnalysisContext context,
    IInvocationOperation operation,
    KnownSymbols symbols,
    DiagnosticDescriptor rule)
{
    public IInvocationOperation Operation { get; } = operation;

    public KnownSymbols Symbols { get; } = symbols;

    public IMethodSymbol Method => Operation.TargetMethod;

    public string Name => Method.Name;

    public InvocationExpressionSyntax Syntax { get; } = (InvocationExpressionSyntax)operation.Syntax;

    public SemanticModel Model { get; } = operation.SemanticModel!;

    public CancellationToken CancellationToken => context.CancellationToken;

    /// <summary>
    /// The value under test, or null for an assertion on <c>Should</c>.
    /// </summary>
    public IOperation? Actual => Method.IsExtensionMethod ? Unconverted(Argument(Method.Parameters[0].Name)) : null;

    /// <summary>
    /// The value the call gives a parameter, without the conversion to the parameter's type.
    /// </summary>
    public IOperation? this[string parameter] => Unconverted(Argument(parameter));

    /// <summary>
    /// The type an assertion such as <c>ShouldNotBeOfType</c> is given, as a type argument or a <c>typeof</c>.
    /// </summary>
    public ITypeSymbol? ExpectedType =>
        Method.TypeArguments is [var argument] ? argument : (this["expected"] as ITypeOfOperation)?.TypeOperand;

    /// <summary>
    /// Whether nothing reads what the assertion returns.
    /// </summary>
    public bool ResultIsDiscarded
    {
        get
        {
            IOperation result = Operation;
            while (true)
            {
                switch (result.Parent)
                {
                    case IConditionalAccessOperation access when access.WhenNotNull == result:
                    // x.ConfigureAwait(false) as a statement discards x too.
                    case IInvocationOperation { TargetMethod.Name: "ConfigureAwait" } configured when configured.Instance == result:
                        result = result.Parent;
                        break;

                    default:
                        return result.Parent is IExpressionStatementOperation;
                }
            }
        }
    }

    /// <summary>
    /// Reports on the assertion, from the start of its expression to the end of its name, so that a long argument list
    /// isn't underlined.
    /// </summary>
    public void Report(params object[] messageArgs)
    {
        var accesses = NullConditionalChain.Around(Syntax);
        var start = accesses.Count > 0 ? accesses[0].SpanStart : Syntax.SpanStart;
        ReportAt(
            Location.Create(Syntax.SyntaxTree, TextSpan.FromBounds(start, NameOf(Syntax).Span.End)),
            messageArgs);
    }

    public void ReportAt(Location location, params object[] messageArgs) =>
        context.ReportDiagnostic(Diagnostic.Create(rule, location, messageArgs));

    /// <summary>
    /// The assertion <see cref="Report"/> reported on.
    /// </summary>
    public static InvocationExpressionSyntax? Find(SyntaxNode root, TextSpan reported) =>
        root.FindToken(reported.End - 1).Parent?.FirstAncestorOrSelf<InvocationExpressionSyntax>(
            invocation => NameOf(invocation).Span.End == reported.End);

    public static IOperation? Unconverted(IOperation? value)
    {
        while (value is IConversionOperation { IsImplicit: true, OperatorMethod: null } conversion)
            value = conversion.Operand;
        return value;
    }

    private static SyntaxNode NameOf(InvocationExpressionSyntax invocation) => invocation.Expression switch
    {
        MemberAccessExpressionSyntax access => access.Name.Identifier.Parent!,
        MemberBindingExpressionSyntax binding => binding.Name,
        var name => name
    };

    private IOperation? Argument(string parameter)
    {
        foreach (var argument in Operation.Arguments)
        {
            if (argument.Parameter?.Name == parameter && argument.ArgumentKind != ArgumentKind.DefaultValue)
                return argument.Value;
        }

        return null;
    }
}
