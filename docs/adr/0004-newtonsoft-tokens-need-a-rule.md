---
status: accepted
---

# Comparing Newtonsoft.Json tokens without an equality rule throws

A Newtonsoft.Json `JToken` enumerates its children, and a single value has none. So without an equality rule any two single values were equal, and `o["Type"].ShouldBe("WRONG")` passed ([#1533](https://github.com/shouldly/shouldly/issues/1533)). `UseEquality<JToken>(JToken.DeepEquals)` fixes it, but nothing told those who needed the line that they did: their tests passed.

So when an assertion compares two tokens that no rule covers, it throws an `InvalidOperationException` that gives the line to add. It isn't a `ShouldAssertException`, as the two haven't been found to differ.

## Consequences

- **The library knows one name of a library it doesn't reference**, and uses it only to refuse. What makes two tokens equal is still for the rule to say.
- **Everybody who compares tokens adds a line**, once for each test project. The error can't be missed, and works in every language, on every framework, and under NativeAOT.
- **Only the check throws.** A failure message compares more than the check did, and an exception from there would hide the failure.
- **It is for `JToken` alone.** Many types enumerate their own kind and are compared correctly by their items. Types that ship with .NET belong in the library, which can refer to them, as it does for `System.Text.Json`.

## Considered options

- **Generate the registration**, from a list of types in the package's props ([#1580](https://github.com/shouldly/shouldly/pull/1580)). Rejected: it adds a source generator to every build and several public names, and still lets the tests pass in F#, Visual Basic, most .NET Framework projects and those that use `packages.config`.
- **Compare any type that enumerates its own kind by its own equality** ([#1574](https://github.com/shouldly/shouldly/pull/1574)). Rejected: `JObject` and `JArray` define none, so two that hold the same JSON would differ.
- **Call `DeepEquals` by reflection.** Rejected: it makes the library decide what equality means for a type of somebody else's, and trimming can break it.
- **An analyzer.** Rejected: it can't see whether a rule is registered.
