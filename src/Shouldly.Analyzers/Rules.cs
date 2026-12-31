using Microsoft.CodeAnalysis;

namespace Shouldly.Analyzers;

/// <summary>
/// The rules, numbered from SHLDLY1001. Numbers below 1000 are for the build warnings in Shouldly.targets.
/// </summary>
/// <remarks>
/// A rule belongs here only if the assertion it reports can't do its job, never because there is another way to write
/// it. A rule added after 5.0 starts as <see cref="DiagnosticSeverity.Info"/> and becomes a warning only in a major
/// version. See docs/adr/0002-analyzers-in-the-main-package.md.
/// </remarks>
internal static class Rules
{
    public static readonly DiagnosticDescriptor SkippedByNullConditional = Create(
        "SHLDLY1001",
        "An assertion after a null-conditional operator can be skipped",
        "'{0}' is skipped when '{1}' is null, and the test passes. Check it with 'ShouldNotBeNull' first, put everything before '.{0}' in parentheses, or use an 'if' to skip it on purpose.",
        DiagnosticSeverity.Warning);

    public static readonly DiagnosticDescriptor NotAwaited = Create(
        "SHLDLY1002",
        "An async assertion is not awaited",
        "'{0}' is not awaited, so the test doesn't see it fail. Await the task it returns.",
        DiagnosticSeverity.Error);

    public static readonly DiagnosticDescriptor AssertsOnTask = Create(
        "SHLDLY1003",
        "The assertion checks the task, not its result",
        "'{0}' checks the {1}, not its result. Await it first.",
        DiagnosticSeverity.Warning);

    public static readonly DiagnosticDescriptor NeverRuns = Create(
        "SHLDLY1004",
        "The returned work is never awaited or run",
        "'{0}' doesn't {1} the {2} this returns, so it misses anything that goes wrong there. {3}.",
        DiagnosticSeverity.Warning);

    public static readonly DiagnosticDescriptor StrayArgument = Create(
        "SHLDLY1005",
        "The argument is not part of the check",
        "'{0}' doesn't check {1}. It is used as the name of the value under test in the failure message.",
        DiagnosticSeverity.Warning);

    public static readonly DiagnosticDescriptor ConditionCannotFail = Create(
        "SHLDLY1006",
        "The condition can't fail the assertion",
        "{0}",
        DiagnosticSeverity.Warning);

    public static readonly DiagnosticDescriptor NeverFails = Create(
        "SHLDLY1007",
        "The assertion can never fail",
        "'{0}' always passes here, because {1}",
        DiagnosticSeverity.Warning);

    private static DiagnosticDescriptor Create(string id, string title, string message, DiagnosticSeverity severity) =>
        new(id, title, message, "Usage", severity, isEnabledByDefault: true,
            helpLinkUri: $"https://docs.shouldly.org/documentation/analyzers/{id.ToLowerInvariant()}");
}
