# SHLDLY1007: The assertion can never fail

**Severity:** warning.

```csharp
order.Total.ShouldNotBeSameAs(0m);
result.ShouldNotBeOfType<IDisposable>();
```

- **`ShouldNotBeSameAs` with a value type** compares references. A value type is boxed as a new object each time, so the two are never the same object, even for equal values. A nullable value type isn't reported, because it is boxed as `null` when it has no value.
- **`ShouldNotBeOfType` with an interface or an abstract class** checks for that exact type, and no object's exact type is an interface or an abstract class.

## How to fix it

Compare values with `ShouldNotBe`, and check for an interface or a base class with `ShouldNotBeAssignableTo`:

```csharp
order.Total.ShouldNotBe(0m);
result.ShouldNotBeAssignableTo<IDisposable>();
```

The opposites, `ShouldBeSameAs` and `ShouldBeOfType`, always fail in these cases, so they need no rule.
