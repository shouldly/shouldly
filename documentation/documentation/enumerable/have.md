# Have

## ShouldHaveCount

<!-- snippet: EnumerableShouldHaveCountExamples.ShouldHaveCount.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldHaveCountExamples.ShouldHaveCount.codeSample.approved.cs'></a>
```cs
var maggie = new Person { Name = "Maggie" };
var homer = new Person { Name = "Homer" };
var simpsonsBabies = new List<Person> { homer, maggie };
simpsonsBabies.ShouldHaveCount(3);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldHaveCountExamples.ShouldHaveCount.codeSample.approved.cs#L1-L4' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldHaveCountExamples.ShouldHaveCount.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldHaveCountExamples.ShouldHaveCount.exceptionText.approved.txt -->
```
simpsonsBabies
    should have 3 items but had
2
    items and was
[Homer, Maggie]
```
<!-- endInclude -->

## ShouldHaveSingleItem

`ShouldHaveSingleItem` returns the item, so you can go on to assert on it.

<!-- snippet: EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem.codeSample.approved.cs'></a>
```cs
var maggie = new Person { Name = "Maggie" };
var homer = new Person { Name = "Homer" };
var simpsonsBabies = new List<Person> { homer, maggie };
simpsonsBabies.ShouldHaveSingleItem();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem.codeSample.approved.cs#L1-L4' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem.exceptionText.approved.txt -->
```
simpsonsBabies
    should have single item but had
2
    items and was
[Homer, Maggie]
```
<!-- endInclude -->

### The single item that matches a condition

To find one item in a longer collection and assert on it, filter the collection first. This fails when no item matches, and when more than one does:

<!-- snippet: EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem_Matching.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem_Matching.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var lenny = new Person { Name = "Lenny", Salary = 40000 };
var sectorSevenG = new List<Person> { homer, lenny };
var worker = sectorSevenG.Where(p => p.Name == "Homer").ShouldHaveSingleItem();
worker.Salary.ShouldBe(40000);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem_Matching.codeSample.approved.cs#L1-L5' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem_Matching.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldHaveSingleItemExamples.ShouldHaveSingleItem_Matching.exceptionText.approved.txt -->
```
worker.Salary
    should be
40000
    but was
30000
```
<!-- endInclude -->
