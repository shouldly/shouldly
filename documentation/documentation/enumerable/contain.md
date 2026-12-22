# Contain

Without a comparer, `ShouldContain` and `ShouldNotContain` compare elements the way [`ShouldBe`](../equality/shouldBe.md) compares values, whatever the collection type. A set (`ISet<T>`, `IReadOnlySet<T>`) or the `Keys` of a `Dictionary`, `SortedDictionary`, `SortedList` or `ReadOnlyDictionary` also contains whatever its own comparer finds, so a `HashSet<string>` created with `StringComparer.OrdinalIgnoreCase` contains `"A"` when it holds `"a"`. Pass an `IEqualityComparer<T>` to compare elements differently.

`Span<T>` and `ReadOnlySpan<T>` have the same `ShouldContain` and `ShouldNotContain` overloads, which compare elements the same way and fail with the same messages (see [Spans](README.md#spans)).

## ShouldContain

<!-- snippet: EnumerableShouldContainExamples.ShouldContain.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldContainExamples.ShouldContain.codeSample.approved.cs'></a>
```cs
var mrBurns = new Person { Name = "Mr.Burns", Salary = 3000000 };
var kentBrockman = new Person { Name = "Kent Brockman", Salary = 3000000 };
var homer = new Person { Name = "Homer", Salary = 30000 };
var millionaires = new List<Person> { kentBrockman, homer };
millionaires.ShouldContain(mrBurns);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldContainExamples.ShouldContain.codeSample.approved.cs#L1-L5' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldContainExamples.ShouldContain.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldContainExamples.ShouldContain.exceptionText.approved.txt -->
```
millionaires
    should contain
Mr.Burns
    but was actually
[Kent Brockman, Homer]
```
<!-- endInclude -->


### With Predicate

<!-- snippet: EnumerableShouldContainExamples.ShouldContain_Predicate.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldContainExamples.ShouldContain_Predicate.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var moe = new Person { Name = "Moe", Salary = 20000 };
var barney = new Person { Name = "Barney", Salary = 0 };
var millionaires = new List<Person> { homer, moe, barney };
millionaires.ShouldContain(m => m.Salary > 1000000);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldContainExamples.ShouldContain_Predicate.codeSample.approved.cs#L1-L5' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldContainExamples.ShouldContain_Predicate.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldContainExamples.ShouldContain_Predicate.exceptionText.approved.txt -->
```
millionaires
    should contain an element satisfying the condition
(m.Salary > 1000000)
    but does not
```
<!-- endInclude -->

`ShouldContain` doesn't return the element it found. To go on and assert on that element, use [`ShouldHaveSingleItem` on the filtered collection](have.md#the-single-item-that-matches-a-condition).


## ShouldNotContain

<!-- snippet: EnumerableShouldNotContainExamples.ShouldNotContain.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldNotContainExamples.ShouldNotContain.codeSample.approved.cs'></a>
```cs
var homerSimpson = new Person { Name = "Homer" };
var homerGlumplich = new Person { Name = "Homer" };
var lenny = new Person { Name = "Lenny" };
var carl = new Person { Name = "carl" };
var clubOfNoHomers = new List<Person> { homerSimpson, homerGlumplich, lenny, carl };
clubOfNoHomers.ShouldNotContain(homerSimpson);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldNotContainExamples.ShouldNotContain.codeSample.approved.cs#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldNotContainExamples.ShouldNotContain.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldNotContainExamples.ShouldNotContain.exceptionText.approved.txt -->
```
clubOfNoHomers
    should not contain
Homer
    but was actually
[Homer, Homer, Lenny, carl]
```
<!-- endInclude -->


### With Predicate

<!-- snippet: EnumerableShouldNotContainExamples.ShouldNotContain_Predicate.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldNotContainExamples.ShouldNotContain_Predicate.codeSample.approved.cs'></a>
```cs
var mrBurns = new Person { Name = "Mr.Burns", Salary = 3000000 };
var kentBrockman = new Person { Name = "Homer", Salary = 3000000 };
var homer = new Person { Name = "Homer", Salary = 30000 };
var millionaires = new List<Person> { mrBurns, kentBrockman, homer };
millionaires.ShouldNotContain(m => m.Salary < 1000000);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldNotContainExamples.ShouldNotContain_Predicate.codeSample.approved.cs#L1-L5' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldNotContainExamples.ShouldNotContain_Predicate.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldNotContainExamples.ShouldNotContain_Predicate.exceptionText.approved.txt -->
```
millionaires
    should not contain an element satisfying the condition
(m.Salary < 1000000)
    but
[Homer]
    do
```
<!-- endInclude -->
