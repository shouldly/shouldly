# ShouldAllSatisfy

Runs the assertions in the condition against every element, and reports every failing element at once with its index. Use [`ShouldAllBe`](allBe.md) when a boolean predicate is enough.

<!-- snippet: EnumerableShouldAllSatisfyExamples.ShouldAllSatisfy.codeSample.approved.cs -->
<a id='snippet-EnumerableShouldAllSatisfyExamples.ShouldAllSatisfy.codeSample.approved.cs'></a>
```cs
var mrBurns = new Person { Name = "Mr.Burns", Salary = 3000000 };
var kentBrockman = new Person { Name = "Kent Brockman", Salary = 3000000 };
var homer = new Person { Name = "Homer", Salary = 30000 };
var millionaires = new List<Person> { mrBurns, kentBrockman, homer };
millionaires.ShouldAllSatisfy(m =>
                {
                    m.Name.ShouldNotBeNullOrWhiteSpace();
                    m.Salary.ShouldBeGreaterThan(1000000);
                });
```
<sup><a href='/src/DocumentationExamples/CodeExamples/EnumerableShouldAllSatisfyExamples.ShouldAllSatisfy.codeSample.approved.cs#L1-L9' title='Snippet source file'>snippet source</a> | <a href='#snippet-EnumerableShouldAllSatisfyExamples.ShouldAllSatisfy.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: EnumerableShouldAllSatisfyExamples.ShouldAllSatisfy.exceptionText.approved.txt -->
```
millionaires
    should all satisfy the condition specified, but some elements do not.
The following errors were found ...
-------------- Element [2] --------------
    m.Salary
        should be greater than
    1000000
        but was
    30000

-----------------------------------------
```
<!-- endInclude -->

An exception from the condition that isn't an assertion failure is reported with its type, and the first one is kept as the `InnerException`. Checking stops once `ShouldlyConfiguration.MaxEnumerableItemsInMessages` elements have failed, and the message then ends with `...`.

The condition has to be synchronous. One that returns a `Task`, such as an `async` lambda, is a compile error, because nothing would await it and its assertions could never fail the test. Await each element's assertions in a `foreach` loop instead.
