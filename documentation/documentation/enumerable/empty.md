# BeEmpty


## ShouldBeEmpty

<!-- snippet: EnumerableShouldBeEmptyExamples.ShouldBeEmpty.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeEmptyExamples.ShouldBeEmpty.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer" };
var powerPlantOnTheWeekend = new List<Person> { homer };
powerPlantOnTheWeekend.ShouldBeEmpty();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeEmptyExamples.ShouldBeEmpty.codeSample.approved.cs#L1-L3' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeEmptyExamples.ShouldBeEmpty.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeEmptyExamples.ShouldBeEmpty.exceptionText.approved.txt -->
```
powerPlantOnTheWeekend
    should be empty but had
1
    item and was
[Homer]
```
<!-- endInclude -->

The message lists the items as their `ToString` writes them. When that doesn't show enough, select what you want to see, rather than building a `customMessage` from the collection:

<!-- snippet: EnumerableShouldBeEmptyExamples.ShouldBeEmpty_SelectingWhatToShow.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeEmptyExamples.ShouldBeEmpty_SelectingWhatToShow.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var mrBurns = new Person { Name = "Mr. Burns", Salary = 1000000 };
var powerPlant = new List<Person> { homer, mrBurns };
var overpaid = powerPlant.Where(_ => _.Salary > 50000);
overpaid.Select(_ => $"{_.Name}: {_.Salary}").ShouldBeEmpty();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeEmptyExamples.ShouldBeEmpty_SelectingWhatToShow.codeSample.approved.cs#L1-L5' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeEmptyExamples.ShouldBeEmpty_SelectingWhatToShow.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeEmptyExamples.ShouldBeEmpty_SelectingWhatToShow.exceptionText.approved.txt -->
```
overpaid.Select(_ => $"{_.Name}: {_.Salary}")
    should be empty but had
1
    item and was
["Mr. Burns: 1000000"]
```
<!-- endInclude -->


## ShouldNotBeEmpty

<!-- snippet: EnumerableShouldBeEmptyExamples.ShouldNotBeEmpty.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeEmptyExamples.ShouldNotBeEmpty.codeSample.approved.cs'></a>
```cs
var moesTavernOnTheWeekend = new List<Person>();
moesTavernOnTheWeekend.ShouldNotBeEmpty();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeEmptyExamples.ShouldNotBeEmpty.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeEmptyExamples.ShouldNotBeEmpty.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeEmptyExamples.ShouldNotBeEmpty.exceptionText.approved.txt -->
```
moesTavernOnTheWeekend
    should not be empty but was
```
<!-- endInclude -->


## ShouldBeNullOrEmpty

<!-- snippet: EnumerableShouldBeEmptyExamples.ShouldBeNullOrEmpty.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeEmptyExamples.ShouldBeNullOrEmpty.codeSample.approved.cs'></a>
```cs
var bart = new Person { Name = "Bart" };
var detentionOnTheLastDayOfSchool = new List<Person> { bart };
detentionOnTheLastDayOfSchool.ShouldBeNullOrEmpty();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeEmptyExamples.ShouldBeNullOrEmpty.codeSample.approved.cs#L1-L3' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeEmptyExamples.ShouldBeNullOrEmpty.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeEmptyExamples.ShouldBeNullOrEmpty.exceptionText.approved.txt -->
```
detentionOnTheLastDayOfSchool
    should be null or empty but had
1
    item and was
[Bart]
```
<!-- endInclude -->


## ShouldNotBeNullOrEmpty

Equivalent to `ShouldNotBeEmpty`, which also fails for null.

<!-- snippet: EnumerableShouldBeEmptyExamples.ShouldNotBeNullOrEmpty.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldBeEmptyExamples.ShouldNotBeNullOrEmpty.codeSample.approved.cs'></a>
```cs
List<Person>? springfieldNuclearSafetyInspections = null;
springfieldNuclearSafetyInspections.ShouldNotBeNullOrEmpty();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldBeEmptyExamples.ShouldNotBeNullOrEmpty.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldBeEmptyExamples.ShouldNotBeNullOrEmpty.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldBeEmptyExamples.ShouldNotBeNullOrEmpty.exceptionText.approved.txt -->
```
springfieldNuclearSafetyInspections (null)
    should not be null or empty
```
<!-- endInclude -->
