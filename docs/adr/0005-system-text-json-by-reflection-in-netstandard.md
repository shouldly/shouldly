---
status: accepted
---

# The netstandard2.0 build compares System.Text.Json by reflection

The .NET build compares two `System.Text.Json` values as JSON. The `netstandard2.0` build, which .NET Framework projects get, doesn't reference the library, and compared them by their members. Those say little of the JSON, so `ShouldBeEquivalentTo` passed on `{"a":1}` and `{"a":2}` ([#1534](https://github.com/shouldly/shouldly/issues/1534)).

As [for Newtonsoft.Json](0004-newtonsoft-tokens-compared-by-deepequals.md), that build now recognizes the types by name, and calls the library's own `DeepEquals` by reflection.

## Consequences

- **Both builds give the same answers and messages**, with nothing to register, when the library is version 9 or later. `NetStandardTests` runs the .NET build's JSON tests against the `netstandard2.0` build.
- **What makes two strings or numbers equal is for the version in use to say.** To version 8, `1` and `1.0` differ.
- **It needs version 9 or later**, which brought `JsonElement.DeepEquals`. Version 8 has only `JsonNode.DeepEquals`, so it can compare nodes but not two elements. Comparing two values that no rule covers, with a version that can't, throws.

## Considered options

- **Fail, and show the rule to register**, as for a `Stream`. Rejected as in 0004: an error that always has the same fix may as well be fixed.
- **Reference the package.** Rejected: it adds a dependency for every .NET Framework project, for the few that compare JSON.
