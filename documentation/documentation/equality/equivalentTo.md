# ShouldBeEquivalentTo

`ShouldBeEquivalentTo` compares two values member by member, all the way down the object graph. Where [`ShouldBe`](shouldBe.md) asks a type's own `Equals`, `ShouldBeEquivalentTo` ignores it and compares what the two values hold:

```csharp
var actual = new Customer { Name = "Homer", Address = new Address { Town = "Springfield" } };
var expected = new Customer { Name = "Homer", Address = new Address { Town = "Springfield" } };

actual.ShouldBe(expected);             // fails: Customer compares by reference
actual.ShouldBeEquivalentTo(expected); // passes: the members hold the same values
```

## How each value is compared

A comparison strategy is selected per node in the object graph:

| Node type | Strategy |
| --- | --- |
| Leaf values: primitives, enums, `string` (ordinal), `Guid`, `DateTime`/`DateTimeOffset`/`TimeSpan`, `Uri`, `Type`, delegates, any other type that ships with .NET and defines its own equality (`CultureInfo`, `IPAddress`, `Encoding`, `Complex`, `Vector3`; tuples and `Memory<T>` excepted, which are compared by their items), `System.Text.Json`'s `JsonNode`, `JsonElement` and `JsonDocument` ([compared as JSON](shouldBe.md#systemtextjson)), `XmlNode` ([compared by its XML](shouldBe.md#systemxml)), and a type with no public members that defines its own equality (`IEquatable<T>` or an `Equals` override, such as NodaTime's `Instant`) | Compared with `Equals` on the expected value, with [exact cross-numeric equality](../upgrade/4to5.md#numbers-of-different-types-are-compared-exactly) (`int 1` ≡ `long 1` ≡ `double 1.0`, but `decimal 0.1` ≢ `double 0.1`); `float`/`double` honour [`DefaultFloatingPointTolerance`](../configuration.md#defaultfloatingpointtolerance) |
| Two values of a type with an equality rule, [given in the options](#deciding-equality-for-one-comparison) or [registered](shouldBe.md#equality-rules-in-shouldbeequivalentto) | Compared by the rule, as one value, whatever the type is |
| C# 15 unions | Compared by what they hold, [as in `ShouldBe`](shouldBe.md#union-types). An empty union is null |
| Dictionaries (`IDictionary`, `IDictionary<,>`, `IReadOnlyDictionary<,>`, immutable variants) and [`NameValueCollection`](../enumerable/shouldBe.md#namevaluecollection) | Matched **by key**, recursing into values |
| Sets (`ISet<>`, `IReadOnlySet<>`, immutable variants) | Order-insensitive |
| Other collections | Order-sensitive, element-by-element, recursing; container type ignored (array ≡ `List<T>`); multidimensional arrays compared by rank and dimensions. Order-insensitive against a dictionary or set, [as in `ShouldBe`](../enumerable/shouldBe.md#dictionaries-and-sets): a `HashSet<T>` has no order to compare with a list's, while a sorted or ordered collection is compared in order |
| Everything else — classes *and* structs | Member-wise and recursive over public properties and fields; indexers skipped |

A type that derives from one of .NET's collection classes and adds members of its own, such as a `List<T>` subclass with a `TotalCount`, has those members compared as well as its items. So does a grouping's `Key`. Members that .NET's own collection types and interfaces declare (`Count`, `Capacity`, `Comparer`, `Keys`, an array's `Length`) are not compared. Neither are the members of a collection type that implements the collection interfaces itself, which is compared by its items alone: nothing tells its state apart from how it holds its items or from views of them, such as a buffer's `Capacity` or a linked list's `Head` and `Tail`.

Cyclic graphs are compared without configuration, and so are structs with a computed property of their own type, such as a vector's `Normalized`. How deep a graph can go is bounded by the call stack: a linked list of about two thousand nodes fits in a 1.5 MB one. The assertion fails where the stack would run out, saying where it stopped. If it stopped because a property returns a new object each time, without end, [ignore that property](#equivalencyoptions) or compare its type [by its own equality](#deciding-equality-for-one-comparison).

## The expected value decides which members are compared

Member selection uses **the expectation's members, with subset semantics**: every member on the expectation must exist and match on the actual object, and extra members on the actual object are ignored. The two values needn't be the same type. So an anonymous type asserts on just the members it carries:

```csharp
person.ShouldBeEquivalentTo(new { Name = "John" });
```

To assert on the type as well, add [`ShouldBeOfType`](ofType.md).

Each expected value is compared by the members of the type it is, whatever type the member or collection holding it declares. A `Circle` in a `List<Shape>` is compared by a circle's members:

```csharp
new List<Shape> { new Circle { Label = "c", Radius = 1 } }
    .ShouldBeEquivalentTo(new List<Shape> { new Circle { Label = "c", Radius = 500 } }); // fails, at Radius
```

The strategy in the table above is chosen the same way, so a `HashSet<T>` held in a member declared as `IEnumerable<T>` is compared as a set. To ask less of a value, expect less: an anonymous type, or an instance of the base type, carries only the members to compare.

## Every difference is found

A failure collects every difference and reports each with its path, rather than stopping at the first:

```csharp
customer.ShouldBeEquivalentTo(new { Name = "Marge", Age = 36 });
```

```
Comparing object equivalence, found 2 differences:

at path:
customer [<anonymous type>]
    Name [System.String]

    Expected value to be
"Marge"
    but was
"Homer"

at path:
customer [<anonymous type>]
    Age [System.Int32]

    Expected value to be
36
    but was
38
```

The message shows the first 10 differences, and ends by saying how many more there are. [`ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages`](../configuration.md#maxequivalencydifferencesinmessages) changes the limit.

When more items than that differ between two sequences of numbers, dates or other plain values, such as two `byte[]`s, they are reported as one difference that shows both sequences and marks the items:

```
Comparing object equivalence, at path:
hash [System.Byte[]]

    Expected value to be
[1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1]
    but was
[0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0]
    difference
[*0*, *0*, *0*, *0*, *0*, 1, *0*, *0*, *0*, *0*, *0*, *0*]
```

Several differences in the members of one value whose type defines its own equality, and agrees that the values differ, are reported as one difference that shows the two values as the type writes them and names the members that differ: a NodaTime `LocalDate` differs once, not at `Day`, `DayOfWeek` and `DayOfYear`. A record, a type without a `ToString` of its own, and values of two different types are reported member by member.

When values differ member by member but their type's own equality calls them equal, the failure ends by saying so, and names the [equality rule](shouldBe.md#equality-rules-in-shouldbeequivalentto) that would compare the type by its own equality.

## A comparison with nothing to compare fails

If a node has no members to compare, such as `new object()`, a struct with no public members and no equality of its own, or a type whose every member is ignored through the options, the assertion fails instead of silently passing:

```
Comparing object equivalence, at path:
new object() [System.Object]

    Found no public members to compare on
System.Object
    which would make the assertion vacuously pass; assert on specific members instead
```

A type with no public members that defines its own equality (`IEquatable<T>` or an `Equals` override) is compared by that equality instead. Otherwise, an [equality rule](shouldBe.md#equality-rules-in-shouldbeequivalentto) for the type says how to compare it, or `MembersToIgnore` leaves out the member that holds it.

## Proxies

A proxy that a library makes at run time, such as an EF Core lazy-loading proxy, is compared as the class it derives from. The members it adds, such as EF Core's `LazyLoader`, are not compared. So two proxies are compared by their entities' members, and so are a proxy and a plain entity, whichever is expected.

This applies to a class made at run time that derives from a compiled class that isn't abstract. Other types made at run time, such as Dynamic LINQ's, are compared by all their members.

Comparing an EF Core proxy reads its navigation properties, which loads them. Those of the actual value are read only when the expected value has them.

## Types to watch out for

- **Opaque types:** two distinct instances of `Stream`, `StringBuilder`, `Regex`, `TextReader`, `TextWriter`, `HttpContent`, `SafeHandle` or `CriticalHandle` always fail without an equality rule, even when they hold the same thing. Their public properties don't show their contents, so comparing those could pass when the contents differ.
- **Types that hide state behind methods:** only public properties and fields are compared, so any other type whose state is exposed through methods can pass with different values. Kafka's `Header` is one: its value comes from `GetValueBytes()`.
- **Dates:** two `DateTimeOffset` values for the same instant with different offsets are equivalent, and `DateTime.Kind` is ignored, as in `ShouldBe`.
- **Exceptions:** a thrown exception doesn't match a newly constructed one, because `TargetSite`, `Source` and `StackTrace` differ. Compare the members that matter, `exception.ShouldBeEquivalentTo(new { Message = "Not found" })`, or add those three to `MembersToIgnore`.

An equality rule changes how any of these is compared, [for one comparison](#deciding-equality-for-one-comparison) or [for every assertion](shouldBe.md#equality-rules-in-shouldbeequivalentto):

```csharp
var options = new EquivalencyOptions()
    .UseEquality<StringBuilder>((expected, actual) => expected.ToString() == actual.ToString())
    .UseEquality<Header>((expected, actual) =>
        expected.Key == actual.Key && expected.GetValueBytes().AsSpan().SequenceEqual(actual.GetValueBytes()))
    .UseEquality<DateTimeOffset>((expected, actual) => expected.EqualsExact(actual))
    .UseEquality<DateTime>((expected, actual) => expected == actual && expected.Kind == actual.Kind);
```

## `EquivalencyOptions`

```csharp
actual.ShouldBeEquivalentTo(expected, new EquivalencyOptions
{
    IgnoreOrder = true, // order-insensitive collection comparison
    MembersToIgnore =
    {
        "Id",                   // skip this member wherever it appears
        "Profile.LastModified", // skip it in this place only
    },
});
```

A name with dots in `MembersToIgnore` is a path from the value under test. It goes through collections and dictionaries without naming an item or a key, so `Orders.Id` skips the `Id` of every order in `Orders`. When the value under test is a collection itself, the path starts at its items.

Lists and arrays are compared in order unless `IgnoreOrder` is set. Dictionaries and sets are matched by key and in any order either way.

### Deciding equality for one comparison

`UseEquality<T>` says how two values of a type are compared, in this comparison only: timestamps within a tolerance, strings ignoring case, or an entity by its ID rather than its members. It takes a function, called with the expected value first, or an `IEqualityComparer<T>`, and returns the options, so calls chain:

```csharp
var options = new EquivalencyOptions()
    .UseEquality<DateTime>((expected, actual) => (expected - actual).Duration() <= TimeSpan.FromSeconds(1))
    .UseEquality(StringComparer.OrdinalIgnoreCase)
    .UseOwnEquality(typeof(Result<,>));

order.ShouldBeEquivalentTo(expectedOrder, options);
```

`UseOwnEquality` is shorthand for comparing a type by its own `Equals` (`IEquatable<T>` or `object.Equals`, called on the expected value) instead of member by member. It accepts a closed type (`UseOwnEquality<Money>()`), an open generic type definition (`UseOwnEquality(typeof(Result<,>))`), or a type predicate (`UseOwnEquality(t => t.Namespace == "NodaTime")`), and is available on both `EquivalencyOptions` and `ShouldlyConfiguration`. Because it delegates to the type's own `Equals`, wrapped values inside a generic union (such as a `List<T>` inside `Result<List<int>, Error>`) are compared the way that `Equals` compares them rather than structurally; on `ShouldlyConfiguration`, keep predicate rules scoped to dedicated value-object libraries, namespaces, or marker attributes rather than broad application namespaces. If reading a member throws (for example, an inactive getter on a `Result<T, E>` or `Option<T>` union type), `ShouldBeEquivalentTo` reports the thrown exception at that member's path (with the thrown exception preserved as `InnerException`) instead of failing with a raw reflection error, and notes the `UseOwnEquality` registration when the type's own equality calls the values equal.

A rule covers its type and the type's subtypes, wherever two of them meet in the graph: members, collection elements, dictionary keys and values. It is never called with `null`. Two values it covers are compared by the rule, as one value, so `IgnoreOrder` and `MembersToIgnore` don't reach inside them. When several apply, the one for the most specific type wins; of equally specific ones, the one added last. A failure names the rule that decided:

```
Comparing object equivalence, at path:
customer [Customer]
    City [System.String]

    Expected value to be
"Paris"
    but was
"london"
    and the equality rule for String says they are not equal
```

The options' rules are asked before any [registered with `ShouldlyConfiguration.UseEquality`](shouldBe.md#equality-rules-in-shouldbeequivalentto), which decide only for values none of the options' rules covers.

## Equality rules

A type's own `Equals` is ignored, unless the type has no public members to walk or ships with .NET, but an equality rule never is: one [given in the options](#deciding-equality-for-one-comparison) with `UseEquality`, or one registered for every assertion with `ShouldlyConfiguration.UseEquality`. Two values a rule covers are compared by the rule, as one value, wherever they sit in the graph. See [Equality rules in `ShouldBeEquivalentTo`](shouldBe.md#equality-rules-in-shouldbeequivalentto).

## Coming from FluentAssertions

[Migrating from FluentAssertions](../migrating-from-fluentassertions.md#object-equivalence-shouldbeequivalentto) lists where `ShouldBeEquivalentTo` deliberately differs from `BeEquivalentTo`.

## Trimming and AOT

`ShouldBeEquivalentTo` reads the members of a type by reflection, which finds none on a type that trimming or NativeAOT has stripped. In a project that publishes that way, reference the `Shouldly.SourceGeneration` package. It generates the code that reads them:

```xml
<PackageReference Include="Shouldly.SourceGeneration" Version="..." />
```

There is nothing to change in the tests. The generator finds each `ShouldBeEquivalentTo` call, and generates a shape for every type it can see will be compared:

- the types of the two arguments, and of their members and items, and of theirs in turn;
- the types created in the arguments, or where the local variables they use are declared. `new List<Shape> { new Circle() }` gets a shape for `Circle`.

Anonymous types and private nested types work too. It needs C# 9 or later, and does nothing in F# and VB projects.

### Types the generator can't see

A type needs `[GenerateEquivalencyShape]` when nothing at the call says it will turn up: a `Circle` that the code under test puts in a member of type `Shape`, one assigned to a `Shape` variable after its declaration, or a value passed through a helper method as an `object` or a type parameter. Put it on the type, or name the type on the test assembly:

```csharp
[assembly: GenerateEquivalencyShape(typeof(Circle))]
```

The generator also stops at a member whose type has more than eight generic types or arrays inside one another, as a type can refer to ever deeper versions of itself. Name such a type in the same way if a comparison reaches it.

Without a shape, and with [reflection turned off](#when-reflection-is-used), the assertion throws a `NotSupportedException`. It names every type the comparison needed a shape for, with the attributes to paste into the test project:

```
ShouldBeEquivalentTo has no generated shape for Shop.Order or 1 other type in this comparison, and can't use reflection (the "Shouldly.Equivalency.IsReflectionEnabledByDefault" feature switch is off).

Add to the test project:
[assembly: GenerateEquivalencyShape(typeof(Shop.Order))]
[assembly: GenerateEquivalencyShape(typeof(Shop.Card))]
```

A type that another of the attributes already covers isn't listed. Nor is one that the comparison didn't get to, such as the type of an item when the two collections have different counts. In a published trimmed or NativeAOT app, the types that only an unknown type leads to can't be listed either, so run the tests without publishing first.

The value is never compared as its base type instead, as that would compare less. An object compared with itself needs no shape, so the same mock can be on both sides, although its type is made at run time and can't be named.

Most of .NET's own collections and common values, such as a `List<T>`, a LINQ query or a `Guid`, need no shape. Less common ones do, and these are the likeliest to turn up. Name them when the call doesn't show their type:

- the groups of a `GroupBy`, for their `Key`: `typeof(IGrouping<string, Order>)`;
- a collection that the expected object asks a member of, as `new { Count = 1 }` does: `typeof(List<Order>)`;
- a dictionary that isn't an `IDictionary`, such as an `ExpandoObject` or a regular expression's `GroupCollection`.

A few types can't have a shape, mainly an anonymous type with a member of a private type. The build warns about each with [SHLDLY2001](../analyzers/shldly2001.md).

### Unions

A C# 15 union gets a shape for each type it can hold. On .NET 11, that is all a `union` needs.

Trimming removes what Shouldly reads two other kinds of union by: a hand-written one that doesn't implement .NET's `IUnion`, and any union compiled for .NET 10 or earlier. The generated code reads those too, for every assertion and not only `ShouldBeEquivalentTo`. When no `ShouldBeEquivalentTo` call mentions the union, name it:

```csharp
[assembly: GenerateEquivalencyShape(typeof(Pet))]
```

Without that, an assertion on such a union throws a `NotSupportedException` that says so.

### When reflection is used

With `PublishAot` or `PublishTrimmed` in the project file, the package turns reflection off, and the published app compares with generated shapes alone. This applies to an ordinary run of the project too, so that a missing shape shows up there and not only once it is published. In any other project, a type with no generated shape is compared by reflection as usual.

To decide for yourself, set the property:

```xml
<ShouldlyEquivalencyIsReflectionEnabledByDefault>false</ShouldlyEquivalencyIsReflectionEnabledByDefault>
```

Both ways of reading members give the same results. The one difference is that a failure may list the members of .NET's own types, such as an `Exception`, in another order.
