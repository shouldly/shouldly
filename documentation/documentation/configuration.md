# Configuration

Shouldly has a few configuration options:


## DefaultFloatingPointTolerance

A linear tolerance used when an assertion compares two `float`, `double`, or `Half` values and wasn't given
a tolerance of its own. `decimal` and integer values are always compared exactly.

```csharp
ShouldlyConfiguration.DefaultFloatingPointTolerance = 1e-9;

(0.1 + 0.2).ShouldBe(0.3);                                // passes
new Point(0.1 + 0.2).ShouldBeEquivalentTo(new Point(0.3)); // passes
```

It applies to:

- `ShouldBe` and `ShouldNotBe`, including collections (with or without `ignoreOrder`), spans and
  memory, and the items of a tuple or `KeyValuePair`
- membership and set assertions: `ShouldContain`, `ShouldNotContain`, `ShouldBeOneOf`,
  `ShouldNotBeOneOf`, `ShouldBeSubsetOf`, and `ShouldBeUnique`
- `ShouldContainKeyAndValue` and `ShouldNotContainValueForKey`
- the leaf values that `ShouldBeEquivalentTo` compares, wherever they sit in the graph: members,
  collection elements, dictionary keys and values, and the members of records and tuples

A `float`, `double`, or `Half` inside a value compared with its own `Equals` isn't reached by the tolerance.
For example, `ShouldBe` on two records uses the record's `Equals`, which compares its `double`
members exactly. Use `ShouldBeEquivalentTo` to compare them member by member.

The setting is a plain static field, not scoped to the logical call context, so a test that changes
it should restore the previous value when it's done.

**Default value:** 0.0d


## DefaultTaskTimeout

`Should.Throw(Func<Task>)` blocks, the timeout is a safeguard for deadlocks.

Shouldly runs the lambda without a synchronisation context, but deadlocks are still possible. Use `Should.ThrowAsync` to be safe then await the returned task to prevent possible deadlocks.

**Default value:** 10 seconds


## UseEquality

Registers what equality means for a type and its subtypes, for a type whose own `Equals` or items don't capture it. `ShouldBe`, `ShouldNotBe`, the collection, dictionary and membership assertions ask the rule wherever they compare two values of that type, at any depth, and never walk them as collections, except to match their elements when you pass `ignoreOrder: true`. `ShouldBeEquivalentTo` asks it too, and compares two values a rule covers by the rule [instead of member by member](equality/shouldBe.md#equality-rules-in-shouldbeequivalentto). Register rules once, before any test runs, for example from a module initializer:

```csharp
// Compare LINQ to XML nodes as XML
ShouldlyConfiguration.UseEquality<XNode>(XNode.DeepEquals);

// Compare an enumerable type or value object with its own Equals rather than its items or members
ShouldlyConfiguration.UseOwnEquality<IdBag>();

// Cover an open generic family (such as Result<T, E> or Option<T>) or a dedicated value-object namespace
ShouldlyConfiguration.UseOwnEquality(typeof(Result<,>));
ShouldlyConfiguration.UseOwnEquality(t => t.Namespace == "NodaTime");
```

Keep a global predicate rule scoped to a dedicated value-object library, namespace, or marker attribute (such as `NodaTime`, `UnitsNet`, or `[ValueObject]`) rather than a broad application namespace that mixes DTOs, records, and custom collections — the rule applies globally to both `ShouldBe` (stopping collection walking) and `ShouldBeEquivalentTo` (stopping member-wise comparison). Note also that `UseOwnEquality` delegates to the type's own `Equals`, so wrapped values inside a generic union such as `Result<List<int>, Error>` are compared the way that `Equals` compares them rather than structurally.

`System.Text.Json`'s `JsonNode`, `JsonElement` and `JsonDocument` need no rule on .NET 10 and later: every assertion, `ShouldBeEquivalentTo` included, [compares them as JSON](equality/shouldBe.md#systemtextjson).

See [Types with their own equality](equality/shouldBe.md#types-with-their-own-equality) for details.

To decide equality for one `ShouldBeEquivalentTo` rather than for every assertion, give its options a rule with [`EquivalencyOptions.UseEquality`](equality/equivalentTo.md#deciding-equality-for-one-comparison). That rule is asked before the registered ones.

## ShouldlyEqualityRule

An MSBuild item that registers an equality rule for a type of another library, in every C# project that references the library. Shouldly comes with one, for [Newtonsoft.Json](equality/shouldBe.md#newtonsoftjson):

```xml
<ItemGroup>
  <ShouldlyEqualityRule Include="Newtonsoft.Json.Linq.JToken" Method="DeepEquals" />
</ItemGroup>
```

`Include` is the full name of the type. `Method` is a static method that takes two values of the type and returns whether they are equal: only its name when the type declares it, or else its full name, such as `MyCompany.Testing.MoneyRules.AreEqual`. Shouldly generates the code that registers it when the test assembly is loaded. An item for a type the project can't see is skipped, so one list can serve many projects. That includes a type of an assembly it references only under an [alias](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/extern-alias).

For one project, [`UseEquality`](#useequality) in code does the same, and the compiler checks it. An item is for:

- **a whole solution**, from a `Directory.Build.props`
- **a package**, which can add an item in its own `buildTransitive` props, so that Shouldly compares its types well without either depending on the other
- **going without a rule that Shouldly or a package adds**: `<ShouldlyEqualityRule Remove="Newtonsoft.Json.Linq.JToken" />` in the project file. An item for the same type replaces it.

To go without all of them, those of packages included, set `DisableShouldlyEqualityRules` in the project file, or in a `Directory.Build.props` for a whole solution. No code is generated then:

```xml
<PropertyGroup>
  <DisableShouldlyEqualityRules>true</DisableShouldlyEqualityRules>
</PropertyGroup>
```

A rule registered in code always decides before one from an item. An item that names a type the project has, but no suitable method, is reported as [SHLDLY3001](analyzers/shldly3001.md). A generic type can't have an item.

The generated code needs C# 11, or C# 9 where the project has `ModuleInitializerAttribute`, as every project for .NET 5 and later does. .NET Framework and .NET Standard projects don't have it unless they, or a library that shares its internals with them, declare it, and their default is C# 7.3. In a project with an older C# version, and in F# and Visual Basic, nothing is generated. Register rules in code there, from your test framework's setup for the whole assembly, such as xUnit v3's `AssemblyFixture`, NUnit's `[SetUpFixture]` or MSTest's `[AssemblyInitialize]`.

When several test projects run in one process, the first item registered for a type is the one that applies, and the same one again does nothing.

**Default value:** no rules


## MaxStringLengthInMessages

How many characters of the actual and expected values a string assertion echoes back in its
failure message. Longer values are truncated, and the message says so along with the value's
full length:

```
actual
    should be
"Lorem ipsum dolor sit amet" (truncated to 1000 of 42317 characters, see ShouldlyConfiguration.MaxStringLengthInMessages)
```

This only bounds the verbatim echo. The `difference` section is always computed from the full,
untruncated values, so lowering this can never hide a difference — it just trims the surrounding
noise. Raise it when you want more of the raw value in the message:

```csharp
ShouldlyConfiguration.MaxStringLengthInMessages = 20000;
```

Scoped to the logical call context, so it flows through `async`/`await` and concurrent tests get
their own value.

**Default value:** 1000

Note that the `difference` section has its own fixed limits, independent of this setting: it shows
at most 3 differing regions, at most 20 changed lines per side in line mode, and windows each
region to roughly 60 characters of surrounding context. `ShouldContain` and friends separately clip
the searched string to 100 characters, since the useful information there is the substring, not the
haystack.


## MaxEnumerableItemsInMessages

How many items of a collection or sequence a failure message shows. Longer ones are cut off and
end with `...`:

```
naturals
    should be
[0, 1]
    but was
[0, 1, 2, 3, 4, ...]
    difference
[0, 1, *2*, *3*, *4*, ...]
```

This also bounds how far Shouldly reads a sequence to describe it, so a failing assertion on an
infinite or very long lazy sequence returns promptly instead of hanging. Unlike
`MaxStringLengthInMessages`, it applies to the `difference` section too, since a sequence may never
end: a difference past the limit is not shown. Raise it when you need to see further into long
collections:

```csharp
ShouldlyConfiguration.MaxEnumerableItemsInMessages = 5000;
```

Scoped to the logical call context, so it flows through `async`/`await` and concurrent tests get
their own value.

**Default value:** 1000


## DiffStyle

Character set used for the markers that point at a difference. `Unicode` uses `▼`/`▲`, `Ascii`
uses `v`/`^` for terminals that can't render the arrows.

**Default value:** `DiffStyle.Unicode`


## EscapeStyle

How control characters are rendered in difference output.

| Value              | `\r\n` renders as |
| ------------------ | ----------------- |
| `CStyle`           | `\r`, `\n`        |
| `ControlPictures`  | `␍`, `␊`          |
| `Descriptive`      | `<CR>`, `<LF>`    |

Scoped to the logical call context, so it flows through `async`/`await` and concurrent tests get
their own value.

**Default value:** `EscapeStyle.CStyle`
