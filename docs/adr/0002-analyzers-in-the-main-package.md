---
status: accepted
---

# Analyzers in the main package, for assertions that can't do their job

Some mistakes compile, run and pass: `person?.Name.ShouldBe("Homer")` when `person` is null (#710), or `Should.ThrowAsync(...)` that nothing awaits. The library can't catch these at run time, because it isn't called, or can't tell. Shouldly 5 ships Roslyn analyzers for them.

## What a rule may report

A rule reports an assertion that can't do its job: it is skipped, isn't awaited, or passes whatever the value is. A rule never reports an assertion that works but could be written another way, such as `list.Count.ShouldBe(1)` for `ShouldHaveSingleItem`. A build shouldn't fail over how somebody chose to express a check.

An assertion that always fails needs no rule either. The test says so.

## Shipping

- **In the Shouldly package.** The people who need the rules are those who don't know about the trap, and so won't look for a second package. Total downloads of opt-in analyzers, as a share of their library's, in December 2026: FluentAssertions 2%, NSubstitute 12%, NUnit 26%.
- **One switch turns them off.** `DisableShouldlyAnalyzers`, an MSBuild property. `ExcludeAssets="analyzers"` on the `PackageReference` would be the usual way, but has no effect in current SDKs.
- **Severity.** SHLDLY1002 (not awaited) is an error, because there is no good reason to write that. The rest are warnings. SHLDLY1001 (`?.`) was an error up to 5.0.0-preview.3. Trying that in open source projects showed that some of these assertions are meant to be skipped for null, and an error stopped the upgrade over them (#1554).
- **New rules after 5.0 start as suggestions.** They become warnings or errors only in a major version, because a new warning breaks a build that treats warnings as errors.
- **Numbered from SHLDLY1001.** Numbers below 1000 are for the build warnings in `Shouldly.targets`, so that adding one of either never takes a number meant for the other.
- **Compiled against Roslyn 4.8**, the first .NET 8 SDK's. An older compiler skips the analyzers with a CS9057 warning.

## The trap overloads stay

The overloads marked `[Obsolete(error: true)]`, such as `Should.Throw(Task)`, are not replaced by a rule. They also work in F# and VB, and with the analyzers turned off.

They can't cover `ValueTask`. An overload for `Func<ValueTask>` beside the one for `Func<Task>` makes every async lambda ambiguous (#753), so that is a rule, SHLDLY1004.

## Considered options

- **A separate package that Shouldly depends on**, as xUnit and MSTest do. Rejected: it allows separate versions, which rules about Shouldly's own overloads don't need, and is a second package to release.
- **A separate, opt-in package.** Rejected: see the downloads above.
- **Report a `?.` after a value the compiler knows isn't null.** Rejected: the assertion runs. The `?.` is only redundant, which is a different warning, and not Shouldly's.
