<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/shouldly/shouldly/master/assets/logo_dark.svg">
  <img alt="Shouldly Logo" width="350" src="https://raw.githubusercontent.com/shouldly/shouldly/master/assets/logo.svg">
</picture>

---

[![CI](https://github.com/shouldly/shouldly/actions/workflows/CI.yml/badge.svg?branch=master)](https://github.com/shouldly/shouldly/actions/workflows/CI.yml)
[![NuGet](https://img.shields.io/nuget/dt/shouldly.svg)](https://www.nuget.org/packages/Shouldly)
[![NuGet](https://img.shields.io/nuget/vpre/shouldly.svg)](https://www.nuget.org/packages/Shouldly)

Shouldly is an assertion library for .NET that focuses on giving great error messages when an assertion fails, while being simple and terse.

This is the old *Assert* way, here with xUnit:

```csharp
Assert.Equal(1337, contestant.Points);
```

For your troubles, you get this message when it fails:

```text
Assert.Equal() Failure: Values differ
Expected: 1337
Actual:   0
```

How it **Should** be:

```csharp
contestant.Points.ShouldBe(1337);
```

Which is just syntax, so far, but check out the message when it fails:

```text
contestant.Points
    should be
1337
    but was
0
```

The message names the code before *ShouldBe*, so you can tell what went wrong without opening the test. Shouldly works with any test framework, including xUnit, NUnit, MSTest and TUnit.

Read more about Shouldly and its features in the [documentation](https://docs.shouldly.org/).

## Installation

Install [Shouldly from NuGet](https://www.nuget.org/packages/Shouldly) with the .NET CLI, or through your IDE's NuGet package manager:

```bash
dotnet add package Shouldly
```

This installs the latest stable release. Shouldly 5 is in preview: to try it, add `--prerelease`.

In Shouldly 5, to have `ShouldMatchApproved` display a diff of the expected and actual files, install the `Shouldly.DiffEngine` package as well:

```bash
dotnet add package Shouldly.DiffEngine --prerelease
```

Then turn it on once, before your tests run:

```csharp
ShouldMatchConfiguration.ShouldMatchApprovedDefaults.ConfigureDiffEngine();
```

## Contributing
Contributions to Shouldly are very welcome. For guidance, please see [CONTRIBUTING.md](CONTRIBUTING.md)
