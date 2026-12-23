; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
SHLDLY0002 | Usage | Error | An assertion after a null-conditional operator can be skipped
SHLDLY0003 | Usage | Error | An async assertion is not awaited
SHLDLY0004 | Usage | Warning | The assertion checks the task, not its result
SHLDLY0005 | Usage | Warning | The returned work is never awaited or run
SHLDLY0006 | Usage | Warning | The argument is not part of the check
SHLDLY0007 | Usage | Warning | The condition can't fail the assertion
SHLDLY0008 | Usage | Warning | The assertion can never fail
