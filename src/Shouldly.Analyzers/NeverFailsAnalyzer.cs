using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Shouldly.Analyzers;

/// <summary>
/// SHLDLY1007: <c>5.ShouldNotBeSameAs(5)</c> and <c>value.ShouldNotBeOfType&lt;IDisposable&gt;()</c>. The assertions
/// they are the opposite of always fail, which needs no rule.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NeverFailsAnalyzer() : AssertionAnalyzer(Rules.NeverFails)
{
    private protected override void Analyze(AssertionCall call)
    {
        switch (call.Name)
        {
            case "ShouldNotBeSameAs" when (BoxedType(call.Actual) ?? BoxedType(call["expected"])) is { } type:
                call.Report(call.Name, $"'{Display(type)}' is a value type, and is boxed as a new object each time. Use 'ShouldNotBe'.");
                break;

            case "ShouldNotBeOfType" when NeverExactType(call) is { } type:
                call.Report(call.Name, $"no value's exact type is {Describe(type)} '{Display(type)}'. Use 'ShouldNotBeAssignableTo'.");
                break;
        }
    }

    // A Nullable<T> without a value is boxed as null, and two nulls are the same.
    private static ITypeSymbol? BoxedType(IOperation? value) =>
        value?.Type is { IsValueType: true, OriginalDefinition.SpecialType: not SpecialType.System_Nullable_T } type ? type : null;

    private static ITypeSymbol? NeverExactType(AssertionCall call)
    {
        var type = call.Method.TypeArguments is [var argument] ? argument : (call["expected"] as ITypeOfOperation)?.TypeOperand;
        return type is { TypeKind: TypeKind.Interface } or { TypeKind: TypeKind.Class, IsAbstract: true } ? type : null;
    }

    private static string Describe(ITypeSymbol type) => type.TypeKind == TypeKind.Interface ? "the interface" : "the abstract class";

    private static string Display(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
}
