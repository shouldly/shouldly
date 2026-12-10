# NotThrow


## ShouldNotThrowAction

<!-- snippet: ShouldNotThrowExamples.ShouldNotThrowAction.codeSample.approved.cs -->
<a id='snippet-ShouldNotThrowExamples.ShouldNotThrowAction.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var denominator = 0;
Should.NotThrow(() =>
                {
                    var y = homer.Salary / denominator;
                });
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldNotThrowExamples.ShouldNotThrowAction.codeSample.approved.cs#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldNotThrowExamples.ShouldNotThrowAction.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldNotThrowExamples.ShouldNotThrowAction.exceptionText.approved.txt -->
```
`var y = homer.Salary / denominator;`
    should not throw but threw
System.DivideByZeroException
    with message
"Attempted to divide by zero."
```
<!-- endInclude -->

## ShouldNotThrow Action Extension

<!-- snippet: ShouldNotThrowExamples.ShouldNotThrowActionExtension.codeSample.approved.cs -->
<a id='snippet-ShouldNotThrowExamples.ShouldNotThrowActionExtension.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var denominator = 0;
var action = () =>
                {
                    var y = homer.Salary / denominator;
                };
action.ShouldNotThrow();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldNotThrowExamples.ShouldNotThrowActionExtension.codeSample.approved.cs#L1-L7' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldNotThrowExamples.ShouldNotThrowActionExtension.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldNotThrowExamples.ShouldNotThrowActionExtension.exceptionText.approved.txt -->
```
`action()`
    should not throw but threw
System.DivideByZeroException
    with message
"Attempted to divide by zero."
```
<!-- endInclude -->

## ShouldNotThrow specific exception

`ShouldNotThrow<TException>` verifies that a specific exception type is not thrown. Exceptions of other types are not caught and will propagate to the caller.

It also takes a function that returns a `Task`, such as an `async` lambda, and blocks until the task completes, optionally within a timeout: `Should.NotThrow<DivideByZeroException>(() => payBonusAsync(), TimeSpan.FromSeconds(5))`. In an async test, `ShouldNotThrowAsync<TException>` (below) awaits the task instead of blocking.

<!-- snippet: ShouldNotThrowExamples.ShouldNotThrowSpecificException.codeSample.approved.cs -->
<a id='snippet-ShouldNotThrowExamples.ShouldNotThrowSpecificException.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var denominator = 0;
Should.NotThrow<DivideByZeroException>(() =>
                {
                    var y = homer.Salary / denominator;
                });
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldNotThrowExamples.ShouldNotThrowSpecificException.codeSample.approved.cs#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldNotThrowExamples.ShouldNotThrowSpecificException.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldNotThrowExamples.ShouldNotThrowSpecificException.exceptionText.approved.txt -->
```
`var y = homer.Salary / denominator;`
    should not throw
System.DivideByZeroException
    but did, with message
"Attempted to divide by zero."
```
<!-- endInclude -->

## ShouldNotThrowAsync specific exception

`ShouldNotThrowAsync<TException>` is the async counterpart of `ShouldNotThrow<TException>`. The task fails the assertion only when it throws `TException` (or a type derived from it). Exceptions of other types are not caught and will propagate to the caller. That includes the `TaskCanceledException` of a cancelled task, unless `TException` covers it.

<!-- snippet: ShouldNotThrowExamples.ShouldNotThrowAsyncSpecificException.codeSample.approved.cs -->
<a id='snippet-ShouldNotThrowExamples.ShouldNotThrowAsyncSpecificException.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var denominator = 0;
async Task payBonusAsync()
                {
                    await Task.Yield();
                    homer.Salary += homer.Salary / denominator;
                }
await Should.NotThrowAsync<DivideByZeroException>(() => payBonusAsync());
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldNotThrowExamples.ShouldNotThrowAsyncSpecificException.codeSample.approved.cs#L1-L8' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldNotThrowExamples.ShouldNotThrowAsyncSpecificException.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldNotThrowExamples.ShouldNotThrowAsyncSpecificException.exceptionText.approved.txt -->
```
`payBonusAsync()`
    should not throw
System.DivideByZeroException
    but did, with message
"Attempted to divide by zero."
```
<!-- endInclude -->

## ShouldNotThrowFunc

<!-- snippet: ShouldNotThrowExamples.ShouldNotThrowFunc.codeSample.approved.cs -->
<a id='snippet-ShouldNotThrowExamples.ShouldNotThrowFunc.codeSample.approved.cs'></a>
```cs
string? name = null;
Should.NotThrow(() => new Person(name!));
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldNotThrowExamples.ShouldNotThrowFunc.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldNotThrowExamples.ShouldNotThrowFunc.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldNotThrowExamples.ShouldNotThrowFunc.exceptionText.approved.txt -->
```
`new Person(name!)`
    should not throw but threw
System.ArgumentNullException
    with message
"Value cannot be null. (Parameter 'name')"
```
<!-- endInclude -->


## ShouldNotThrow Func Extension

<!-- snippet: ShouldNotThrowExamples.ShouldNotThrowFuncExtension.codeSample.approved.cs -->
<a id='snippet-ShouldNotThrowExamples.ShouldNotThrowFuncExtension.codeSample.approved.cs'></a>
```cs
string? name = null;
var func = () => new Person(name!);
func.ShouldNotThrow();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldNotThrowExamples.ShouldNotThrowFuncExtension.codeSample.approved.cs#L1-L3' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldNotThrowExamples.ShouldNotThrowFuncExtension.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldNotThrowExamples.ShouldNotThrowFuncExtension.exceptionText.approved.txt -->
```
`func()`
    should not throw but threw
System.ArgumentNullException
    with message
"Value cannot be null. (Parameter 'name')"
```
<!-- endInclude -->

## ShouldNotThrowFuncOfTask

<!-- snippet: ShouldNotThrowExamples.ShouldNotThrowFuncOfTask.codeSample.approved.cs -->
<a id='snippet-ShouldNotThrowExamples.ShouldNotThrowFuncOfTask.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var denominator = 0;
Should.NotThrow(() =>
                {
                    var task = Task.Factory.StartNew(
                        () =>
                        {
                            var y = homer.Salary / denominator;
                        });
                    return task;
                });
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldNotThrowExamples.ShouldNotThrowFuncOfTask.codeSample.approved.cs#L1-L11' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldNotThrowExamples.ShouldNotThrowFuncOfTask.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldNotThrowExamples.ShouldNotThrowFuncOfTask.exceptionText.approved.txt -->
```
`var task = Task.Factory.StartNew( () => { var y = homer.Salary / denominator; }); return task;`
    should not throw but threw
System.DivideByZeroException
    with message
"Attempted to divide by zero."
```
<!-- endInclude -->
