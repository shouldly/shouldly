using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Shouldly.Analyzers;

/// <summary>
/// SHLDLY1004: <c>Should.NotThrow(() => service.SaveAsync())</c> where <c>SaveAsync</c> returns a ValueTask. Shouldly
/// has no overloads for one, because an async lambda would be ambiguous between them and those for a Task (#753), so
/// the call binds to an overload that takes any value, and passes once it has the ValueTask. The same goes for
/// anything else that can be awaited, such as what <c>ConfigureAwait</c> returns.
/// </summary>
/// <remarks>
/// <c>Throw</c> isn't included: it fails unless the delegate itself throws.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NeverRunsAnalyzer() : AssertionAnalyzer(Rules.NeverRuns)
{
    private protected override void Analyze(AssertionCall call)
    {
        // NotThrow returns what the delegate did, and the caller can await that. CompleteIn does too, but by then the
        // timeout has been and gone.
        if (!(call.Name is "NotThrow" or "ShouldNotThrow" && call.ResultIsDiscarded) && call.Name != "CompleteIn")
            return;

        foreach (var argument in call.Operation.Arguments)
        {
            if (argument.Parameter?.Type.TypeKind != TypeKind.Delegate || Returned(AssertionCall.Unconverted(argument.Value)) is not var (type, isCall))
                continue;

            if (IsAwaitedByCaller(type, call))
                call.Report(call.Name, "await", type!.Name, "Pass an async lambda that awaits it");
            else if (call.Symbols.IsAsyncEnumerable(type))
                call.Report(call.Name, "enumerate", "IAsyncEnumerable", "Pass an async lambda that enumerates it");
            else if (type?.TypeKind == TypeKind.Delegate && !isCall)
                call.Report(call.Name, "call", "delegate", "Pass the delegate itself, or call it in the lambda");
        }
    }

    /// <summary>
    /// Whether a type can be awaited, but isn't a Task, which Shouldly awaits itself: a ValueTask, what ConfigureAwait
    /// returns, or a library's own. One that is only awaitable through an extension method may not be work at all.
    /// </summary>
    private static bool IsAwaitedByCaller(ITypeSymbol? type, AssertionCall call) =>
        type is not null
        && !call.Symbols.IsTask(type)
        && call.Model.LookupSymbols(call.Syntax.SpanStart, type, "GetAwaiter").Any(member =>
            member is IMethodSymbol { IsStatic: false, Parameters.IsEmpty: true, IsGenericMethod: false } method
            && method.ReturnType.GetMembers("IsCompleted").Any());

    /// <summary>
    /// What a delegate returns, and whether that is the result of a call. A delegate that a call returns has at least
    /// had the code that builds it run, which can be the point of the test.
    /// </summary>
    private static (ITypeSymbol? Type, bool IsCall)? Returned(IOperation? argument)
    {
        switch (argument)
        {
            case IDelegateCreationOperation { Target: IMethodReferenceOperation reference }:
                return (reference.Method.ReturnType, true);

            case IDelegateCreationOperation { Target: IAnonymousFunctionOperation { Symbol.IsAsync: false } lambda }:
                // An expression-bodied lambda converted to an Action discards the expression's value.
                if (lambda is { Symbol.ReturnsVoid: true, Syntax: LambdaExpressionSyntax { ExpressionBody: not null }, Body.Operations: [IExpressionStatementOperation statement, ..] })
                    return (statement.Operation.Type, true);

                var values = lambda.Body.Descendants().OfType<IReturnOperation>()
                    .Where(value => IsIn(lambda, value))
                    .Select(value => AssertionCall.Unconverted(value.ReturnedValue))
                    .FirstOrDefault(value => value != null);
                return (values?.Type, values is IInvocationOperation);

            case { Type: INamedTypeSymbol { DelegateInvokeMethod: { } invoke } }:
                return (invoke.ReturnType, true);

            default:
                return null;
        }
    }

    private static bool IsIn(IAnonymousFunctionOperation lambda, IOperation operation)
    {
        var function = operation.Parent;
        while (function is not (null or IAnonymousFunctionOperation or ILocalFunctionOperation))
            function = function.Parent;
        return function == lambda;
    }
}
