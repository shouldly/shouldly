---
status: accepted
---

# Default equality rules come from the build

Some types can't be compared well without being told how. Newtonsoft.Json's `JToken` enumerates its children, and a single value has none, so without an equality rule any two single values are equal ([#1533](https://github.com/shouldly/shouldly/issues/1533)). `UseEquality<JToken>(JToken.DeepEquals)` fixes it, but nothing tells those who need the line that they do: their tests pass.

So the build adds the line for them. `Shouldly.props` lists types and methods as `ShouldlyEqualityRule` items, and a generator in the Shouldly package registers those a project can see.

## Consequences

- **The library knows nothing of Newtonsoft.Json.** What Shouldly knows of it is one line of data in a props file. The generated code is ordinary C# that names the method, so it needs no reflection.
- **The list can be added to.** A solution or a package can add an item, and a project can remove one of ours. The item's name and metadata are therefore public, and can be added to but not changed. So is `EqualityRuleRegistry`, which code compiled into other assemblies calls.
- **A default never overrides a user.** The generated code can run after a rule is registered in code, so the order of registration can't decide. A default is asked last, however specific it is.
- **It never breaks a build or a test run.** The generator leaves out a type the project can't see, and has the compiler check the rest before it writes them, as only the compiler knows what will compile. A missing assembly at run time leaves its rule out too. Many projects reference Newtonsoft.Json without using it, as older versions of `Microsoft.NET.Test.Sdk` bring it in.
- **It isn't an analyzer**, and has an assembly of its own, so that `DisableShouldlyAnalyzers` doesn't change what is equal. `DisableShouldlyEqualityRules` is the switch that does.
- **It reaches C# alone.** F# has neither source generators nor module initializers, and Visual Basic has no module initializers, nor has C# 7.3, which .NET Framework projects default to. Those users still have to register the rule, as the docs say.

## What belongs in the list

A type from outside .NET that is compared wrongly without a rule, and has a public method that compares two of it. Types that ship with .NET belong in the library, which can refer to them and so covers every language, as it does for `System.Text.Json`.

## Considered options

- **Recognise `JToken` by name in the library**, and call `DeepEquals` by reflection. Rejected: it hides knowledge of one library in the core, and trimming can break it.
- **Compare any type that enumerates its own kind by its own equality** ([#1574](https://github.com/shouldly/shouldly/pull/1574)). Rejected: `JObject` and `JArray` define none, so two that hold the same JSON failed `ShouldBe` and passed `ShouldNotBe`. Of the 20 or so libraries we looked at, only Newtonsoft.Json had such a type that tests would compare.
- **Write the code with MSBuild alone.** Rejected: MSBuild can't tell whether a type has the method, so an old version of a library would break the build.
- **A separate package.** Rejected for the reason the [analyzers](0002-analyzers-in-the-main-package.md) aren't one: those who need it don't know to look.
