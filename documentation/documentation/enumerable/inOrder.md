# ShouldBeInOrder

`ShouldBeInOrder` asserts that a sequence is sorted: ascending, unless you pass `SortDirection.Descending`. Equal neighbours are in order either way, so `[1, 1, 2]` is in ascending order.

## Ascending

<!-- snippet: EnumerableShouldBeInOrderExamples.ShouldBeInOrder.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeInOrderExamples.ShouldBeInOrder.codeSample.approved.cs'></a>
```cs
var simpsonsKidsAges = new List<int> { 1, 10, 8 };
simpsonsKidsAges.ShouldBeInOrder();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeInOrderExamples.ShouldBeInOrder.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeInOrderExamples.ShouldBeInOrder.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeInOrderExamples.ShouldBeInOrder.exceptionText.approved.txt -->
```
simpsonsKidsAges
    should be in ascending order but was not.
    The first out-of-order item was found at index 2:
8
```
<!-- endInclude -->


## Descending

<!-- snippet: EnumerableShouldBeInOrderExamples.ShouldBeInOrder_Descending.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeInOrderExamples.ShouldBeInOrder_Descending.codeSample.approved.cs'></a>
```cs
var simpsonsKidsAges = new List<int> { 10, 1, 8 };
simpsonsKidsAges.ShouldBeInOrder(SortDirection.Descending);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeInOrderExamples.ShouldBeInOrder_Descending.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeInOrderExamples.ShouldBeInOrder_Descending.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeInOrderExamples.ShouldBeInOrder_Descending.exceptionText.approved.txt -->
```
simpsonsKidsAges
    should be in descending order but was not.
    The first out-of-order item was found at index 2:
8
```
<!-- endInclude -->


## With a comparer

Items are compared with `Comparer<T>.Default`. Pass an `IComparer<T>` after the direction to compare them differently:

<!-- snippet: ShouldBeInOrderWithAComparer -->
<a id='snippet-ShouldBeInOrderWithAComparer'></a>
```cs
var barflies = new List<string> { "Carl", "Lenny", "barney" };
barflies.ShouldBeInOrder(SortDirection.Ascending, StringComparer.Ordinal); // capitals come first
```
<sup><a href='/src/DocumentationExamples/EnumerableShouldBeInOrderExamples.cs#L35-L40' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBeInOrderWithAComparer' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

To check the order of one member, select it: `people.Select(_ => _.Age).ShouldBeInOrder()`.


## Not in order

There is no `ShouldNotBeInOrder`. Compare the sequence with a sorted copy of itself:

<!-- snippet: ShouldNotBeInOrder -->
<a id='snippet-ShouldNotBeInOrder'></a>
```cs
int[] numbers = [1, 3, 2];
numbers.ShouldNotBe([.. numbers.Order()]);           // not in ascending order
numbers.ShouldNotBe([.. numbers.OrderDescending()]); // not in descending order
```
<sup><a href='/src/DocumentationExamples/EnumerableShouldBeInOrderExamples.cs#L46-L52' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldNotBeInOrder' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

If the sequence isn't an array or a list, call `ToArray()` on it first: `set.ToArray().ShouldNotBe([.. set.Order()])`. `ShouldNotBe` ignores the order of a set such as `HashSet<T>`, so without `ToArray()` this would fail for every set.

`Order` and `OrderDescending` need .NET 7 or later. On earlier versions, use `OrderBy(_ => _)` and `OrderByDescending(_ => _)`.
