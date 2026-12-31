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

`System.Text.Json`'s `JsonNode`, `JsonElement` and `JsonDocument` need no rule: every assertion, `ShouldBeEquivalentTo` included, [compares them as JSON](equality/shouldBe.md#systemtextjson). Nor does [Newtonsoft.Json's `JToken`](equality/shouldBe.md#newtonsoftjson), or [`System.Xml`'s `XmlNode`](equality/shouldBe.md#systemxml), which is compared by its XML.

See [Types with their own equality](equality/shouldBe.md#types-with-their-own-equality) for details.

To decide equality for one `ShouldBeEquivalentTo` rather than for every assertion, give its options a rule with [`EquivalencyOptions.UseEquality`](equality/equivalentTo.md#deciding-equality-for-one-comparison). That rule is asked before the registered ones.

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
region to roughly 60 characters of surrounding context. In line mode, a line longer than 100
characters is shortened to about 100 around its first difference. `ShouldContain` and friends
separately clip the searched string to 100 characters, since the useful information there is the
substring, not the haystack.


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


## MaxEquivalencyDifferencesInMessages

How many differences a [`ShouldBeEquivalentTo`](equality/equivalentTo.md#every-difference-is-found) failure
message shows. Every difference is still found and counted, and the message ends by saying how many it left out:

```
... and 22 more differences (see ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages)
```

When more items than this differ between two sequences of numbers, dates or other plain values, the message
shows the two sequences with those items marked, and counts them as one difference.

```csharp
ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages = 50;
```

Scoped to the logical call context, so it flows through `async`/`await` and concurrent tests get
their own value.

**Default value:** 10


## DiffStyle

Character set used for the markers that point at a difference. `Unicode` uses `▼`/`▲`, `Ascii`
uses `v`/`^` for terminals that can't render the arrows.

**Default value:** `DiffStyle.Unicode`


## EscapeStyle

How control characters are rendered in failure messages, both in difference output and in the values
a message shows. A line feed in a string value is kept as a line break, so multi-line text stays readable.

| Value              | `\r\n` renders as |
| ------------------ | ----------------- |
| `CStyle`           | `\r`, `\n`        |
| `ControlPictures`  | `␍`, `␊`          |
| `Descriptive`      | `<CR>`, `<LF>`    |

Scoped to the logical call context, so it flows through `async`/`await` and concurrent tests get
their own value.

**Default value:** `EscapeStyle.CStyle`
