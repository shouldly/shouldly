# SHLDLY1005: The argument is not part of the check

**Severity:** warning.

```csharp
names.ShouldContain("Bart", "Lisa", "Maggie");
```

This only looks for `"Bart"`. `ShouldContain` takes one expected value. `"Lisa"` becomes the custom message, and `"Maggie"` lands in `actualExpression`, the parameter that holds the text of the value under test for the failure message.

After a predicate there is one more such parameter, `predicateExpression`, which holds the text of the predicate.

It happens with format arguments too, which Shouldly's custom messages don't take: `total.ShouldBe(10, "wrong total for {0}", name)`.

## How to fix it

Check each value:

```csharp
names.ShouldContain("Bart");
names.ShouldContain("Lisa");
names.ShouldContain("Maggie");
```

For a message, use an interpolated string: `total.ShouldBe(10, $"wrong total for {name}")`.

## What it doesn't report

- `names.ShouldContain("Bart", "Lisa")`, because `"Lisa"` could be meant as the message.
- An argument passed by name, `actualExpression: "names"`.
- A [custom assertion](../extending.md) that passes on the expression it captured.
