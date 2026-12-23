# Analyzers

The Shouldly package contains analyzers that report assertions which can't do their job: they are skipped, never awaited, or pass whatever the value is. There is nothing to install, and they need the .NET 8 SDK or Visual Studio 2022 17.8, or later.

They don't report code that works but could be written another way. How you write an assertion is up to you.

| Rule | Severity | Reports |
| --- | --- | --- |
| [SHLDLY0002](shldly0002.md) | Error | An assertion after `?.`, which is skipped when the value is null |
| [SHLDLY0003](shldly0003.md) | Error | An async assertion that is not awaited |
| [SHLDLY0004](shldly0004.md) | Warning | An assertion on a task rather than its result |
| [SHLDLY0005](shldly0005.md) | Warning | A `ValueTask` or other work that is returned to `NotThrow` or `CompleteIn`, but never awaited or run |
| [SHLDLY0006](shldly0006.md) | Warning | An argument that isn't part of the check |
| [SHLDLY0007](shldly0007.md) | Warning | A condition that can't fail `ShouldSatisfy` |
| [SHLDLY0008](shldly0008.md) | Warning | An assertion that can never fail |

`SHLDLY0001` isn't an analyzer. It is a build warning that your `LangVersion` is too old for Shouldly to show the asserted expression in its messages.

A rule added in a minor version starts as a suggestion, which doesn't affect a build. It can only become a warning or an error in a major version.

## Turning rules off

To turn a rule off, or change its severity, set it in an `.editorconfig`:

```ini
[*.cs]
dotnet_diagnostic.SHLDLY0004.severity = none
```

To allow one assertion, use `#pragma warning disable SHLDLY0004` around it, which works for the errors too.

To turn every rule off, set `DisableShouldlyAnalyzers` in the project file, or in a `Directory.Build.props` for a whole solution:

```xml
<PropertyGroup>
  <DisableShouldlyAnalyzers>true</DisableShouldlyAnalyzers>
</PropertyGroup>
```

`ExcludeAssets="analyzers"` on the `PackageReference` doesn't do this. The .NET SDK runs a package's analyzers regardless.
