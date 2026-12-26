using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Shouldly.Analyzers;

/// <summary>
/// SHLDLY1002: <c>Should.ThrowAsync&lt;Exception&gt;(...);</c> as a statement. The compiler's own CS4014 only reports
/// this in a method that is already async.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnawaitedAssertionAnalyzer() : AssertionAnalyzer(Rules.NotAwaited)
{
    private protected override void Analyze(AssertionCall call)
    {
        // The definition's return type: ShouldNotBeNull returns a task when it is given one, but isn't async.
        if (call.Symbols.IsTask(call.Method.OriginalDefinition.ReturnType) && call.ResultIsDiscarded)
            call.Report(call.Name);
    }
}
