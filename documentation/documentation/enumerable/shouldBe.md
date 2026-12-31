# ShouldBe

<!-- snippet: EnumerableShouldBeExamples.ShouldBe.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeExamples.ShouldBe.codeSample.approved.cs'></a>
```cs
var apu = new Person { Name = "Apu" };
var homer = new Person { Name = "Homer" };
var skinner = new Person { Name = "Skinner" };
var barney = new Person { Name = "Barney" };
var theBeSharps = new List<Person> { homer, skinner, barney };
theBeSharps.ShouldBe([apu, homer, skinner, barney]);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeExamples.ShouldBe.codeSample.approved.cs#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeExamples.ShouldBe.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeExamples.ShouldBe.exceptionText.approved.txt -->
```
theBeSharps
    should be
[Apu, Homer, Skinner, Barney]
    but was
[Homer, Skinner, Barney]
    difference
[*Homer*, *Skinner*, *Barney*, *]
```
<!-- endInclude -->

## Dictionaries and sets

The order an inherently unordered dictionary or set (`Dictionary<TKey, TValue>`, `HashSet<T>`, `ConcurrentDictionary<TKey, TValue>`, `ImmutableDictionary<TKey, TValue>`, `ImmutableHashSet<T>`, `FrozenSet<T>`, etc.) enumerates in isn't part of its value. When **at least one side** is an inherently unordered dictionary or set, `ShouldBe` and `ShouldNotBe` compare the two collections in any order: a `Dictionary` equals a `SortedDictionary`, an `OrderedDictionary` or a `List<KeyValuePair<TKey, TValue>>` with the same entries, and a `HashSet` equals a `SortedSet`, a list, an array or a LINQ query with the same elements. This applies at any depth, so a dictionary inside a list, or a set inside a dictionary, is compared the same way:

```cs
new HashSet<int> { 3, 2, 1 }.ShouldBe([1, 2, 3]);                           // passes
set.Where(x => x > 0).ShouldBe(set);                                        // passes
new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 }
    .ShouldBe([new("b", 2), new("a", 1)]);                                  // passes
new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 }
    .ShouldBe(new SortedDictionary<string, int> { ["a"] = 1, ["b"] = 2 });  // passes
```

A sorted or ordered collection (`SortedSet`, `SortedDictionary`, `SortedList`, `ImmutableSortedSet`, `ImmutableSortedDictionary`, `OrderedDictionary`, or any dictionary or set that can be indexed by position) keeps an order of its own. When **both sides** keep an order — such as a `SortedSet` against a list or another `SortedSet`, or an `OrderedDictionary` against a list or another `OrderedDictionary` — they are compared **in order**. Pass `ignoreOrder: true` if you want to ignore their order:

```cs
var newestFirst = new SortedSet<int>(Comparer<int>.Create((x, y) => y.CompareTo(x))) { 1, 2, 3 };

newestFirst.ShouldBe([3, 2, 1]);                                            // passes
newestFirst.ShouldBe([1, 2, 3]);                                            // fails: compared in order
newestFirst.ShouldBe(new SortedSet<int> { 1, 2, 3 });                       // fails: both keep an order
newestFirst.ShouldBe(new SortedSet<int> { 1, 2, 3 }, ignoreOrder: true);    // passes
newestFirst.ShouldBe(new HashSet<int> { 1, 2, 3 });                         // passes: HashSet is unordered
```

A dictionary's entries are matched by key, and their values compared, each the way `ShouldBe` compares a single value, as `ShouldBeEquivalentTo` matches them. Neither dictionary's own key comparer takes part, so a dictionary created with `StringComparer.OrdinalIgnoreCase` holding `"A"` doesn't equal one holding `"a"`. Two dictionaries are compared this way whatever else they enumerate, such as MSBuild's `PropertyDictionary<T>`, whose own enumerator yields its values. To compare only the values, compare them as an `IEnumerable<T>` of those. The failure message lists each key that is missing, isn't expected, or has a different value:

<!-- snippet: EnumerableShouldBeExamples.ShouldBeDictionary.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeExamples.ShouldBeDictionary.codeSample.approved.cs'></a>
```cs
var duffStock = new Dictionary<string, int> { ["Duff"] = 12, ["Duff Lite"] = 6, ["Duff Dry"] = 3 };
duffStock.ShouldBe(new Dictionary<string, int> { ["Duff Dry"] = 3, ["Duff"] = 24, ["Raspberry Duff"] = 1 });
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeExamples.ShouldBeDictionary.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeExamples.ShouldBeDictionary.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeExamples.ShouldBeDictionary.exceptionText.approved.txt -->
```
duffStock
    should be
[["Duff Dry" => 3], ["Duff" => 24], ["Raspberry Duff" => 1]]
    but was
[["Duff" => 12], ["Duff Lite" => 6], ["Duff Dry" => 3]]
    difference
["Duff"] should be 24 but was 12
["Raspberry Duff"] is missing
["Duff Lite"] is not expected
```
<!-- endInclude -->

A set's elements are matched one for one, also when you pass a `Case` for strings, a tolerance for numbers, or a comparer:

<!-- snippet: EnumerableShouldBeExamples.ShouldBeSet.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeExamples.ShouldBeSet.codeSample.approved.cs'></a>
```cs
var bowlingTeam = new HashSet<string> { "Homer", "Moe", "Otto" };
bowlingTeam.ShouldBe(new HashSet<string> { "Apu", "Homer", "Moe" });
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeExamples.ShouldBeSet.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeExamples.ShouldBeSet.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeExamples.ShouldBeSet.exceptionText.approved.txt -->
```
bowlingTeam
    should be
["Apu", "Homer", "Moe"]
    but was (case sensitive comparison)
["Homer", "Moe", "Otto"]
    difference
"Apu" is missing
"Otto" is not expected
```
<!-- endInclude -->

The views a dictionary gives of its keys and values (`dictionary.Keys`, `dictionary.Values`) are neither dictionaries nor sets, so against a list they are compared in order. Pass `ignoreOrder: true` to compare them in any order.

### NameValueCollection

A `NameValueCollection` enumerates only its keys, but `ShouldBe` and `ShouldBeEquivalentTo` compare it as a dictionary from each key to the values added under it. The same goes for a type derived from it, such as `WebHeaderCollection` or the one `HttpUtility.ParseQueryString` returns:

```cs
HttpUtility.ParseQueryString("a=1&b=2").ShouldBe(HttpUtility.ParseQueryString("b=2&a=1"));  // passes: the order of the keys is ignored
HttpUtility.ParseQueryString("a=1&a=2").ShouldBe(HttpUtility.ParseQueryString("a=2&a=1"));  // fails: the values of a key are compared in order
HttpUtility.ParseQueryString("a=1").ShouldBe(HttpUtility.ParseQueryString("A=1"));          // fails: keys are case-sensitive
```

Keys are case-sensitive, as a dictionary's are, although a `NameValueCollection` looks them up ignoring case by default. Two values under a key differ from one value with a comma in it, a null value from an empty one, and a null key from an empty one. To compare them another way, such as ignoring the case of header names, register an [equality rule](../configuration.md#useequality) for `NameValueCollection`.
