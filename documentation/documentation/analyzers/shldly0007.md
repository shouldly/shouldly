# SHLDLY0007: The condition can't fail the assertion

**Severity:** warning.

```csharp
person.ShouldSatisfy([
    p => p.Name.Equals("Homer"),
    async p => (await p.LoadSpouseAsync()).Name.ShouldBe("Marge")
]);
```

A condition of `ShouldSatisfy` or `Should.Satisfy` fails by throwing, as an assertion does. Neither of these can:

- The first returns a `bool`, which nothing looks at.
- The second is async, and `ShouldSatisfy` doesn't wait for it. It returns at its first `await`, and a failure after that is thrown where the test can't see it, which can crash the test run.

## How to fix it

Assert in each condition, and do any awaiting first:

```csharp
var spouse = await person.LoadSpouseAsync();

person.ShouldSatisfy([
    p => p.Name.ShouldBe("Homer"),
    _ => spouse.Name.ShouldBe("Marge")
]);
```

See also [ShouldSatisfy](../satisfyAllConditions.md).
