# SHLDLY2001: No equivalency shape can be generated for a type

**Severity:** warning. Reported by the `Shouldly.Equivalency.SourceGeneration` package.

```csharp
public class OrderTests
{
    private class Order { public int Id { get; set; } }

    [Fact]
    public void Test() =>
        result.ShouldBeEquivalentTo(new { Order = new Order { Id = 1 } });
}
```

An anonymous type has no name, so the generated code writes out one with the same properties, which the compiler takes for the same type. It can't do that when a property's type is private. In a project [without reflection](../equality/equivalentTo.md#trimming-and-aot), the assertion then throws.

The same goes for a generic type of your own that holds an anonymous type, such as `Holder<T>`, when it has a public property with a private getter: there is no name to look the property up by.

It is also reported for a `[GenerateEquivalencyShape]` that names a type no value has:

- an interface or an abstract class. Name the types that implement it or derive from it. `IGrouping<TKey, TElement>` is an exception, and can be named.
- a generic type without its type arguments. Name each one that is used, such as `typeof(Result<Order>)`.

## How to fix it

Make the type `internal`:

```csharp
internal class Order { public int Id { get; set; } }
```

For a property with a private getter, make the getter `internal`, or use a named type in place of the anonymous one.

A private type is mostly fine elsewhere: as the value compared, or as a member of a type that has a name. The exception is as the key or value of a dictionary type of your own that doesn't implement the non-generic `IDictionary`. Make the type `internal`, or implement `IDictionary`.
