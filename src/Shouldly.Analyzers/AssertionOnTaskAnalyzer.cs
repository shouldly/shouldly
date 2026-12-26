using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Shouldly.Analyzers;

/// <summary>
/// SHLDLY1003: <c>repository.FindAsync(1).ShouldNotBeNull()</c>, which passes whatever the task's result is.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AssertionOnTaskAnalyzer() : AssertionAnalyzer(Rules.AssertsOnTask)
{
    private protected override void Analyze(AssertionCall call)
    {
        // Only the assertions a task passes by being a task. The others fail, and show the task they were given.
        if (call.Name is not ("ShouldNotBeNull" or "ShouldNotBe" or "ShouldNotBeSameAs" or "ShouldNotBeOfType" or "ShouldNotBeAssignableTo"))
            return;

        if (call.Actual is not { } actual || !IsAwaitable(actual.Type) || !IsResultOfCall(actual, call))
            return;

        // A method that returns a Task? says that there may not be one.
        if ((call.Name == "ShouldNotBeNull" || call["expected"] is { ConstantValue: { HasValue: true, Value: null } })
            && call.Model.GetTypeInfo(actual.Syntax, call.CancellationToken).Nullability.FlowState == NullableFlowState.MaybeNull)
            return;

        // Comparing two tasks, to check that a method doesn't cache one, is about the tasks.
        if (IsAwaitable(call["expected"]?.Type))
            return;

        if (call.Name == "ShouldNotBeOfType" && CanBeExactly(call.ExpectedType, actual.Type))
            return;

        call.Report(call.Name, call.Symbols.IsTask(actual.Type) ? "Task" : "ValueTask");

        bool IsAwaitable(ITypeSymbol? type) => call.Symbols.IsTask(type) || call.Symbols.IsValueTask(type);
    }

    /// <summary>
    /// Whether a value can turn out to be exactly a type, which is then its own type or one derived from it.
    /// </summary>
    private static bool CanBeExactly(ITypeSymbol? type, ITypeSymbol? valueType)
    {
        for (; type != null; type = type.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(type, valueType))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Whether the task comes from a call, directly or through a local that is only asserted on. A task held in a
    /// property or a field, such as BackgroundService.ExecuteTask, can be null, and is worth checking for it.
    /// </summary>
    private static bool IsResultOfCall(IOperation task, AssertionCall call)
    {
        if (task is IInvocationOperation)
            return true;

        if (task is not ILocalReferenceOperation { Local: var local })
            return false;

        IOperation body = task;
        while (body.Parent != null)
            body = body.Parent;

        var fromCall = false;
        foreach (var operation in body.Descendants())
        {
            if (operation is IVariableDeclaratorOperation declarator && SymbolEqualityComparer.Default.Equals(declarator.Symbol, local))
            {
                fromCall = AssertionCall.Unconverted(declarator.GetVariableInitializer()?.Value) is IInvocationOperation;
            }
            else if (operation is ILocalReferenceOperation reference && SymbolEqualityComparer.Default.Equals(reference.Local, local))
            {
                var user = reference.Parent;
                while (user is IConversionOperation or IArgumentOperation)
                    user = user.Parent;

                if (user is not IInvocationOperation invocation || !call.Symbols.IsAssertion(invocation.TargetMethod))
                    return false;
            }
        }

        return fromCall;
    }
}
