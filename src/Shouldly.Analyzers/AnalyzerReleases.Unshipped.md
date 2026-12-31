; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
SHLDLY1001 | Usage | Warning | An assertion after a null-conditional operator can be skipped
SHLDLY1002 | Usage | Error | An async assertion is not awaited
SHLDLY1003 | Usage | Warning | The assertion checks the task, not its result
SHLDLY1004 | Usage | Warning | The returned work is never awaited or run
SHLDLY1005 | Usage | Warning | The argument is not part of the check
SHLDLY1006 | Usage | Warning | The condition can't fail the assertion
SHLDLY1007 | Usage | Warning | The assertion can never fail
