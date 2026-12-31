# SHLDLY1001: An assertion after a null-conditional operator can be skipped

**Severity:** warning. **Code fix:** yes.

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

If the assertion is only meant to run when there is a value, use an `if`. It does what the `?.` did, but says so:

```csharp
if (person is not null)
    person.Name.ShouldBe("Homer");
```

When what you check isn't a local variable or a parameter, declare a variable in the `if`. The value is then read once, as it was before:

```csharp
if (exception.InnerException is { } innerException)
    innerException.Message.ShouldBe("Not found");
```

There is a code fix for each of these. The one for the `if` is offered when the assertion is a statement of its own, and needs C# 8 to declare a variable.

If a collection can be missing or empty, use an empty one in place of null:

```csharp
(person?.Children ?? []).ShouldBeEmpty();
```

The assertion may never have run before, so run the tests after fixing it.

## What it doesn't report

- **Assertions that accept null:** `ShouldBeNull`, `ShouldBeNullOrEmpty`, `ShouldBeNullOrWhiteSpace` and `ShouldBe(null)`. Skipping one gives the result that running it would.
- **Values that can't be null:** with nullable reference types enabled, a value the compiler knows isn't null, such as one that has already been through `ShouldNotBeNull`. The `?.` is redundant there, but the assertion runs.
- **Chains that throw for null:** `person?.Name.ShouldNotBeNull() ?? throw new InvalidOperationException()`, which fails the test anyway.

See also [Null](../equality/null.md).
