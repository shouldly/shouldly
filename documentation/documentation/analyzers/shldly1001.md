# SHLDLY1001: An assertion after a null-conditional operator can be skipped

**Severity:** error. **Code fix:** yes.

```csharp
person?.Name.ShouldBe("Homer");
```

Everything after `?.` is part of the null-conditional chain, the assertion included. When `person` is null, C# skips the whole chain, `ShouldBe` is never called, and the test passes.

## How to fix it

If the value should never be null, say so. The failure message then names the value that was null:

```csharp
person.ShouldNotBeNull().Name.ShouldBe("Homer");
```

If null is a valid value, put the chain in parentheses, so that the assertion always runs:

```csharp
(person?.Name).ShouldBe(expectedName);
```

## What it doesn't report

- **Assertions that accept null:** `ShouldBeNull`, `ShouldBeNullOrEmpty`, `ShouldBeNullOrWhiteSpace` and `ShouldBe(null)`. Skipping one gives the result that running it would.
- **Values that can't be null:** with nullable reference types enabled, a value the compiler knows isn't null, such as one that has already been through `ShouldNotBeNull`. The `?.` is redundant there, but the assertion runs.
- **Chains that throw for null:** `person?.Name.ShouldNotBeNull() ?? throw new InvalidOperationException()`, which fails the test anyway.

See also [Null](../equality/null.md).
