# GreaterThan / LessThan

`ShouldBeGreaterThan` is the inverse of `ShouldBeLessThan`.


## ShouldBeGreaterThan

<!-- snippet: ShouldBeGreater_LessThanExamples.ShouldBeGreaterThan.codeSample.approved.cs -->
<a id='snippet-ShouldBeGreater_LessThanExamples.ShouldBeGreaterThan.codeSample.approved.cs'></a>
```cs
var mrBurns = new Person { Name = "Mr. Burns", Salary = 30000 };
mrBurns.Salary.ShouldBeGreaterThan(300000000);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldBeGreater_LessThanExamples.ShouldBeGreaterThan.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBeGreater_LessThanExamples.ShouldBeGreaterThan.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldBeGreater_LessThanExamples.ShouldBeGreaterThan.exceptionText.approved.txt -->
```
mrBurns.Salary
    should be greater than
300000000
    but was
30000
```
<!-- endInclude -->


## ShouldBeGreaterThanOrEqualTo

<!-- snippet: ShouldBeGreater_LessThanExamples.ShouldBeGreaterThanOrEqualTo.codeSample.approved.cs -->
<a id='snippet-ShouldBeGreater_LessThanExamples.ShouldBeGreaterThanOrEqualTo.codeSample.approved.cs'></a>
```cs
var mrBurns = new Person { Name = "Mr. Burns", Salary = 299999999 };
mrBurns.Salary.ShouldBeGreaterThanOrEqualTo(300000000);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldBeGreater_LessThanExamples.ShouldBeGreaterThanOrEqualTo.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBeGreater_LessThanExamples.ShouldBeGreaterThanOrEqualTo.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldBeGreater_LessThanExamples.ShouldBeGreaterThanOrEqualTo.exceptionText.approved.txt -->
```
mrBurns.Salary
    should be greater than or equal to
300000000
    but was
299999999
```
<!-- endInclude -->


## ShouldBeLessThan

<!-- snippet: ShouldBeGreater_LessThanExamples.ShouldBeLessThan.codeSample.approved.cs -->
<a id='snippet-ShouldBeGreater_LessThanExamples.ShouldBeLessThan.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 300000000 };
homer.Salary.ShouldBeLessThan(30000);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldBeGreater_LessThanExamples.ShouldBeLessThan.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBeGreater_LessThanExamples.ShouldBeLessThan.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldBeGreater_LessThanExamples.ShouldBeLessThan.exceptionText.approved.txt -->
```
homer.Salary
    should be less than
30000
    but was
300000000
```
<!-- endInclude -->


## ShouldBeLessThanOrEqualTo

<!-- snippet: ShouldBeGreater_LessThanExamples.ShouldBeLessThanOrEqualTo.codeSample.approved.cs -->
<a id='snippet-ShouldBeGreater_LessThanExamples.ShouldBeLessThanOrEqualTo.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30001 };
homer.Salary.ShouldBeLessThanOrEqualTo(30000);
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldBeGreater_LessThanExamples.ShouldBeLessThanOrEqualTo.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBeGreater_LessThanExamples.ShouldBeLessThanOrEqualTo.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldBeGreater_LessThanExamples.ShouldBeLessThanOrEqualTo.exceptionText.approved.txt -->
```
homer.Salary
    should be less than or equal to
30000
    but was
30001
```
<!-- endInclude -->


## ShouldBePositive

`ShouldBePositive` and `ShouldBeNegative` take a `decimal`, `double`, `float`, `int`, `long` or `short`.

<!-- snippet: ShouldBePositiveNegativeExamples.ShouldBePositive.codeSample.approved.cs -->
<a id='snippet-ShouldBePositiveNegativeExamples.ShouldBePositive.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = -500 };
homer.Salary.ShouldBePositive();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldBePositiveNegativeExamples.ShouldBePositive.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBePositiveNegativeExamples.ShouldBePositive.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldBePositiveNegativeExamples.ShouldBePositive.exceptionText.approved.txt -->
```
homer.Salary
    should be positive but
-500
    is negative
```
<!-- endInclude -->


## ShouldBeNegative

<!-- snippet: ShouldBePositiveNegativeExamples.ShouldBeNegative.codeSample.approved.cs -->
<a id='snippet-ShouldBePositiveNegativeExamples.ShouldBeNegative.codeSample.approved.cs'></a>
```cs
var mrBurns = new Person { Name = "Mr. Burns", Salary = 30000 };
mrBurns.Salary.ShouldBeNegative();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldBePositiveNegativeExamples.ShouldBeNegative.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBePositiveNegativeExamples.ShouldBeNegative.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldBePositiveNegativeExamples.ShouldBeNegative.exceptionText.approved.txt -->
```
mrBurns.Salary
    should be negative but
30000
    is positive
```
<!-- endInclude -->


## Not negative, not positive

Zero is neither positive nor negative, so it fails both assertions. To allow it, compare with zero:

<!-- snippet: NotNegativeNotPositive -->
<a id='snippet-NotNegativeNotPositive'></a>
```cs
var balance = 0;
balance.ShouldBeGreaterThanOrEqualTo(0); // not negative
balance.ShouldBeLessThanOrEqualTo(0);    // not positive
```
<sup><a href='/src/DocumentationExamples/ShouldBePositiveNegativeExamples.cs#L35-L41' title='Snippet source file'>snippet source</a> | <a href='#snippet-NotNegativeNotPositive' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->
