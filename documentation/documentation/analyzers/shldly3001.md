# SHLDLY3001: A ShouldlyEqualityRule item can't be registered

**Severity:** warning.

```xml
<ShouldlyEqualityRule Include="Newtonsoft.Json.Linq.JToken" Method="DeepEqual" />
```

A [`ShouldlyEqualityRule`](../configuration.md#shouldlyequalityrule) item names a type that the project has, but Shouldly can't generate code to register it. Without the rule, values of the type may be compared by their elements or members alone, and assertions on them can pass when they shouldn't. The message says what is wrong.

An item for a type that the project doesn't have isn't reported, as it is there for the projects that do.

## How to fix it

`Method` has to name a static method that the project can call, which takes two values of the type and returns a `bool`. Here, it is `DeepEquals`. When another type declares the method, give its full name:

```xml
<ShouldlyEqualityRule Include="MyCompany.Money" Method="MyCompany.Testing.MoneyRules.AreEqual" />
```

For a generic type, register the rule in code with [`UseEquality`](../configuration.md#useequality).

If the item comes from a package, remove it with `<ShouldlyEqualityRule Remove="..." />` in the project file.
