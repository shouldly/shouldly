# ShouldAllBeEqual

`ShouldAllBeEqual` checks that every element equals the first and returns it, so a non-empty collection of one repeated value can be checked and used in one step. A null or empty collection fails, since it has no element to return. On failure, each distinct value is listed once, in the order first found, with how many elements equal it.

Without a comparer, elements are compared the way [`ShouldBe`](../equality/shouldBe.md) compares values. Pass an `IEqualityComparer<T>` to decide equality yourself; it is used through its `GetHashCode`. Equality within a floating-point tolerance isn't transitive, so two elements that each equal the first may not equal each other.

<!-- snippet: EnumerableShouldAllBeEqualExamples.ShouldAllBeEqual.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldAllBeEqualExamples.ShouldAllBeEqual.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var lenny = new Person { Name = "Lenny", Salary = 30000 };
var carl = new Person { Name = "Carl", Salary = 35000 };
var plantWorkers = new List<Person> { homer, lenny, carl };
plantWorkers.Select(p => p.Salary).ShouldAllBeEqual();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldAllBeEqualExamples.ShouldAllBeEqual.codeSample.approved.cs#L1-L5' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldAllBeEqualExamples.ShouldAllBeEqual.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldAllBeEqualExamples.ShouldAllBeEqual.exceptionText.approved.txt -->
```
plantWorkers.Select(p => p.Salary)
    should all be equal but had
30000 (2 occurrences)
35000 (1 occurrence)
```
<!-- endInclude -->
