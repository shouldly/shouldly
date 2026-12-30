---
status: accepted
---

# The netstandard2.0 build compares System.Text.Json by reflection

The .NET build compares two `System.Text.Json` values as JSON. The `netstandard2.0` build, which .NET Framework, .NET 8 and .NET 9 projects get, doesn't reference the library, and compared them by their members. Those say little of the JSON, so `ShouldBeEquivalentTo` passed on `{"a":1}` and `{"a":2}` ([#1534](https://github.com/shouldly/shouldly/issues/1534)).

As [for Newtonsoft.Json](0004-newtonsoft-tokens-compared-by-deepequals.md), that build now recognizes the types by name, and calls the library's own `DeepEquals` by reflection.

## Consequences

- **Both builds give the same answers and messages**, with nothing to register. `NetStandardTests` runs the .NET build's JSON tests against the `netstandard2.0` build.
- **What makes two strings or numbers equal is for the version in use to say.** To version 8, `1` and `1.0` differ.
- **It needs version 8 or later**, which brought `JsonNode.DeepEquals`. With an older one, comparing two values that no rule covers throws. `JsonElement.DeepEquals` came with version 9, so in version 8 Shouldly walks elements itself.

## Considered options

- **Fail, and show the rule to register**, as for a `Stream`. Rejected as in 0004: an error that always has the same fix may as well be fixed.
- **Reference the package.** Rejected: it adds a dependency for every .NET Framework project, for the few that compare JSON.
