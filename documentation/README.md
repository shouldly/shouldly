# Overview

> **These docs are for Shouldly 5, which is in preview.** The latest stable release is Shouldly 4.3.0, described in the [Shouldly 4 docs](https://github.com/shouldly/shouldly/blob/4.3.0/documentation/SUMMARY.md). To move from 4 to 5, see [Upgrade 4 to 5](documentation/upgrade/4to5.md).

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/shouldly/shouldly/master/assets/logo_dark.svg">
  <img alt="Shouldly Logo" width="350" src="https://raw.githubusercontent.com/shouldly/shouldly/master/assets/logo.svg">
</picture>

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


## Installation

Install [Shouldly from NuGet](https://www.nuget.org/packages/Shouldly) with the .NET CLI, or through your IDE's NuGet package manager:

```bash
dotnet add package Shouldly --prerelease
```

Shouldly 5 is only published as a preview so far, so without `--prerelease` you get 4.3.0.


## Contributing

Contributions to Shouldly are very welcome. For guidance, please see [CONTRIBUTING.md](https://github.com/shouldly/shouldly/blob/master/CONTRIBUTING.md)


## Running on a build server

Failure messages need nothing set up. Since Shouldly 5 the C# compiler supplies the source text that failure messages show, through `CallerArgumentExpression`, so the messages don't depend on PDBs or on the source code being where the tests run. Shouldly 4 read the text from the source file at run time. It needed the test assembly's debug symbols (a PDB, in any format the runtime can read) to map the calling stack frame to a file and line, and the source file had to exist at that path.

A compiler that doesn't supply the text, such as F#'s, leaves the message to start with the value instead.

[`ShouldMatchApproved`](documentation/equality/matchApproved.md) does need the source folders. It reads the `.approved` file from the folder of the test's source file and writes a `.received` file there, even when the test passes. Where those tests run, that folder has to exist and be writable.


## Currently maintained by

* [Stuart Lang](https://github.com/slang25)
* [Simon Cropp](https://github.com/SimonCropp)
* [Joseph Musser](https://github.com/jnm2)

If you are interested in helping out, jump on [Gitter](https://gitter.im/shouldly/shouldly) and have a chat.


## Brought to you by

* Joseph Woodward
* Dave Newman
* Xerxes Battiwalla
* Anthony Egerton
* Peter van der Woude
* Jake Ginnivan
