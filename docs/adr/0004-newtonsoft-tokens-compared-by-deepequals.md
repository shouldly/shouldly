---
status: accepted
---

# Newtonsoft.Json tokens are compared by their own DeepEquals

A Newtonsoft.Json `JToken` enumerates its children, and a single value has none. So by their items any two single values were equal, and `o["Type"].ShouldBe("WRONG")` passed ([#1533](https://github.com/shouldly/shouldly/issues/1533)). `UseEquality<JToken>(JToken.DeepEquals)` fixes it, but nothing told those who needed the line that they did: their tests passed.

Everybody who compares tokens needs that same line. So Shouldly calls `JToken.DeepEquals` itself, by reflection, when no rule covers two tokens.

## Consequences

- **The library knows that one method exists**, in a library it doesn't reference. What makes two tokens equal is still for Newtonsoft.Json to say.
- **There is nothing to add**, in any language, on any framework. A rule registered for tokens still decides first.
- **It works trimmed and under NativeAOT**, as long as the type and the method are looked up by constant names. The trimmer understands those, and keeps the method. It can't follow the type of a value: found that way, the method was gone. `test-nativeaot.ps1` checks this.
- **Without the method it throws**, and never goes back to comparing items. That takes a trimmed app with a copy of Newtonsoft.Json merged into another assembly.
- **It is for `JToken` alone.** Many types enumerate their own kind and are compared correctly by their items. Types that ship with .NET belong in the library too, but it can refer to them, as it does for `System.Text.Json`.

## Considered options

- **Throw, with a message that gives the line to add.** Rejected: an error that always has the same fix may as well be fixed.
- **Generate the registration**, from a list of types in the package's props ([#1580](https://github.com/shouldly/shouldly/pull/1580)). Rejected: it adds a source generator to every build and several public names, and does nothing in F#, Visual Basic, most .NET Framework projects and those that use `packages.config`.
- **Compare any type that enumerates its own kind by its own equality** ([#1574](https://github.com/shouldly/shouldly/pull/1574)). Rejected: `JObject` and `JArray` define none, so two that hold the same JSON would differ.
