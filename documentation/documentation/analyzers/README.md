# Analyzers

The Shouldly package contains analyzers that report assertions which can't do their job: they are skipped, never awaited, or pass whatever the value is. There is nothing to install, and they need the .NET 8 SDK or Visual Studio 2022 17.8, or later.

They don't report code that works but could be written another way. How you write an assertion is up to you.

| Rule | Severity | Reports |
| --- | --- | --- |
| [SHLDLY1001](shldly1001.md) | Error | An assertion after `?.`, which is skipped when the value is null |
| [SHLDLY1002](shldly1002.md) | Error | An async assertion that is not awaited |
| [SHLDLY1003](shldly1003.md) | Warning | An assertion on a task rather than its result |
| [SHLDLY1004](shldly1004.md) | Warning | A `ValueTask` or other work that is returned to `NotThrow` or `CompleteIn`, but never awaited or run |
| [SHLDLY1005](shldly1005.md) | Warning | An argument that isn't part of the check |
| [SHLDLY1006](shldly1006.md) | Warning | A condition that can't fail `ShouldSatisfy` |
| [SHLDLY1007](shldly1007.md) | Warning | An assertion that can never fail |

The [`Shouldly.SourceGeneration`](../equality/equivalentTo.md#trimming-and-aot) package adds one of its own:

| Rule | Severity | Reports |
| --- | --- | --- |
| [SHLDLY2001](shldly2001.md) | Warning | A type that no equivalency shape can be generated for |

One is about the project file rather than an assertion:

| Rule | Severity | Reports |
| --- | --- | --- |
| [SHLDLY3001](shldly3001.md) | Warning | A `ShouldlyEqualityRule` item that can't be registered |

Numbers below 1000 aren't analyzers. They are build warnings about how the project is set up, such as `SHLDLY0001` for a .NET version that Shouldly doesn't support.

A rule added in a minor version starts as a suggestion, which doesn't affect a build. It can only become a warning or an error in a major version.

## Turning rules off

To turn a rule off, or change its severity, set it in an `.editorconfig`:

```ini
[*.cs]
dotnet_diagnostic.SHLDLY1003.severity = none
```

To allow one assertion, use `#pragma warning disable SHLDLY1003` around it, which works for the errors too.

To turn every rule off, set `DisableShouldlyAnalyzers` in the project file, or in a `Directory.Build.props` for a whole solution:

```xml
<PropertyGroup>
  <DisableShouldlyAnalyzers>true</DisableShouldlyAnalyzers>
</PropertyGroup>
```

`ExcludeAssets="analyzers"` on the `PackageReference` doesn't do this. The .NET SDK runs a package's analyzers regardless.

`DisableShouldlyAnalyzers` leaves SHLDLY2001 on, as it comes from the other package, and SHLDLY3001, as the rules it is about decide what is equal. Turn those off by number, with `<NoWarn>` in the project file, or the rules themselves with [`DisableShouldlyEqualityRules`](../configuration.md#shouldlyequalityrule).
