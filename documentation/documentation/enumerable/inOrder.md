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

```cs
names.ShouldBeInOrder(SortDirection.Ascending, StringComparer.OrdinalIgnoreCase);
```

To check the order of one member, select it: `people.Select(p => p.Age).ShouldBeInOrder()`.


## Not in order

There is no `ShouldNotBeInOrder`. Compare the sequence with a sorted copy of itself:

```cs
int[] numbers = [1, 3, 2];

numbers.ShouldNotBe([.. numbers.Order()]);           // passes: not in ascending order
numbers.ShouldNotBe([.. numbers.OrderDescending()]); // passes: not in descending order
```

`Order` and `OrderDescending` need .NET 7 or later. On earlier versions, use `OrderBy(n => n)` and `OrderByDescending(n => n)`.
