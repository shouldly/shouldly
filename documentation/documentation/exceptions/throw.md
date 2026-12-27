# Throw

The exception assertions pass when the thrown exception is the expected type or derives from it, like a `catch` clause. This applies whether the type is given as a type argument or as a `Type`. To require the exact type, use [`ThrowExactly`](#shouldthrowexactly).


## ShouldThrowAction

<!-- snippet: ShouldThrowExamples.ShouldThrowAction.codeSample.approved.cs -->
<a id='snippet-ShouldThrowExamples.ShouldThrowAction.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var denominator = 1;
Should.Throw<DivideByZeroException>(() =>
                {
                    var y = homer.Salary / denominator;
                });
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldThrowExamples.ShouldThrowAction.codeSample.approved.cs#L1-L6' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowExamples.ShouldThrowAction.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldThrowExamples.ShouldThrowAction.exceptionText.approved.txt -->
```
`var y = homer.Salary / denominator;`
    should throw
System.DivideByZeroException
    but did not
```
<!-- endInclude -->


## ShouldThrowAsync

<!-- snippet: ShouldThrowAsync -->
<a id='snippet-ShouldThrowAsync'></a>
```cs
Task doSomething() => Task.CompletedTask;
var exception = await Should.ThrowAsync<DivideByZeroException>(() => doSomething());
```
<sup><a href='/src/Shouldly.Tests/ShouldThrowAsync/FuncOfTaskScenarioAsync.cs#L91-L95' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowAsync' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

Task `doSomething()`<!-- include: FuncOfTaskScenarioAsync.ShouldThrowAsync.approved.txt -->
    should throw
System.DivideByZeroException
    but did not<!-- endInclude -->


## Asserting on the exception

Every assertion on this page returns the exception, so its message, its parameter name or any other property can be asserted on:

<!-- snippet: ShouldThrowExamples.ShouldThrowReturnsTheException.codeSample.approved.cs -->
<a id='snippet-ShouldThrowExamples.ShouldThrowReturnsTheException.codeSample.approved.cs'></a>
```cs
var exception = Should.Throw<ArgumentNullException>(() => new Person(null!));
exception.ParamName.ShouldBe("firstName");
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldThrowExamples.ShouldThrowReturnsTheException.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowExamples.ShouldThrowReturnsTheException.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldThrowExamples.ShouldThrowReturnsTheException.exceptionText.approved.txt -->
```
exception.ParamName
    should be
"firstName"
    but was
"name"
    difference
Expected: "firstName"
Actual:   "name"
```
<!-- endInclude -->

The async assertions return a task, so `await` them first.


## ShouldThrow Action Extension

<!-- snippet: ShouldThrowExamples.ShouldThrowActionExtension.codeSample.approved.cs -->
<a id='snippet-ShouldThrowExamples.ShouldThrowActionExtension.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var denominator = 1;
var action = () =>
                {
                    var y = homer.Salary / denominator;
                };
action.ShouldThrow<DivideByZeroException>();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldThrowExamples.ShouldThrowActionExtension.codeSample.approved.cs#L1-L7' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowExamples.ShouldThrowActionExtension.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldThrowExamples.ShouldThrowActionExtension.exceptionText.approved.txt -->
```
`action()`
    should throw
System.DivideByZeroException
    but did not
```
<!-- endInclude -->


## ShouldThrowFunc

<!-- snippet: ShouldThrowExamples.ShouldThrowFunc.codeSample.approved.cs -->
<a id='snippet-ShouldThrowExamples.ShouldThrowFunc.codeSample.approved.cs'></a>
```cs
Should.Throw<ArgumentNullException>(() => new Person("Homer"));
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldThrowExamples.ShouldThrowFunc.codeSample.approved.cs#L1-L1' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowExamples.ShouldThrowFunc.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldThrowExamples.ShouldThrowFunc.exceptionText.approved.txt -->
```
`new Person("Homer")`
    should throw
System.ArgumentNullException
    but did not
```
<!-- endInclude -->


## ShouldThrow Func Extension

<!-- snippet: ShouldThrowExamples.ShouldThrowFuncExtension.codeSample.approved.cs -->
<a id='snippet-ShouldThrowExamples.ShouldThrowFuncExtension.codeSample.approved.cs'></a>
```cs
var func = () => new Person("Homer");
func.ShouldThrow<ArgumentNullException>();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldThrowExamples.ShouldThrowFuncExtension.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowExamples.ShouldThrowFuncExtension.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldThrowExamples.ShouldThrowFuncExtension.exceptionText.approved.txt -->
```
`func()`
    should throw
System.ArgumentNullException
    but did not
```
<!-- endInclude -->

The extension method takes a `Func<object?>`. A function that returns a value type, such as a `Func<int>`, doesn't convert to one, so call it in a lambda instead:

<!-- snippet: ShouldThrowFuncOfValueType -->
<a id='snippet-ShouldThrowFuncOfValueType'></a>
```cs
Func<int> parse = () => int.Parse("D'oh");

// parse.ShouldThrow<FormatException>() doesn't compile
Should.Throw<FormatException>(() => parse());
```
<sup><a href='/src/DocumentationExamples/ShouldThrowExamples.cs#L64-L71' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowFuncOfValueType' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


## ShouldThrowFuncOfTask

<!-- snippet: ShouldThrowExamples.ShouldThrowFuncOfTask.codeSample.approved.cs -->
<a id='snippet-ShouldThrowExamples.ShouldThrowFuncOfTask.codeSample.approved.cs'></a>
```cs
var homer = new Person { Name = "Homer", Salary = 30000 };
var denominator = 1;
Should.Throw<DivideByZeroException>(() =>
                {
                    var task = Task.Factory.StartNew(
                        () =>
                        {
                            var y = homer.Salary / denominator;
                        });
                    return task;
                });
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldThrowExamples.ShouldThrowFuncOfTask.codeSample.approved.cs#L1-L11' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowExamples.ShouldThrowFuncOfTask.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldThrowExamples.ShouldThrowFuncOfTask.exceptionText.approved.txt -->
```
Task `var task = Task.Factory.StartNew( () => { var y = homer.Salary / denominator; }); return task;`
    should throw
System.DivideByZeroException
    but did not
```
<!-- endInclude -->


## ShouldThrowExactly

`ThrowExactly` and `ShouldThrowExactly` pass only when the thrown exception is exactly the expected type. A derived exception fails the assertion. They have the same overloads as the generic `Throw` and `ShouldThrow`, and return the exception.

<!-- snippet: ShouldThrowExamples.ShouldThrowExactly.codeSample.approved.cs -->
<a id='snippet-ShouldThrowExamples.ShouldThrowExactly.codeSample.approved.cs'></a>
```cs
Should.ThrowExactly<ArgumentException>(() => new Person(null!));
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldThrowExamples.ShouldThrowExactly.codeSample.approved.cs#L1-L1' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowExamples.ShouldThrowExactly.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldThrowExamples.ShouldThrowExactly.exceptionText.approved.txt -->
```
`new Person(null!)`
    should throw exactly
System.ArgumentException
    but threw
System.ArgumentNullException
    with message
"Value cannot be null. (Parameter 'name')"
```
<!-- endInclude -->


## ShouldThrowExactly Extension

<!-- snippet: ShouldThrowExamples.ShouldThrowExactlyExtension.codeSample.approved.cs -->
<a id='snippet-ShouldThrowExamples.ShouldThrowExactlyExtension.codeSample.approved.cs'></a>
```cs
var func = () => new Person(null!);
func.ShouldThrowExactly<ArgumentException>();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldThrowExamples.ShouldThrowExactlyExtension.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowExamples.ShouldThrowExactlyExtension.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldThrowExamples.ShouldThrowExactlyExtension.exceptionText.approved.txt -->
```
`func()`
    should throw exactly
System.ArgumentException
    but threw
System.ArgumentNullException
    with message
"Value cannot be null. (Parameter 'name')"
```
<!-- endInclude -->


## ShouldThrowExactlyAsync

<!-- snippet: ShouldThrowExactlyAsync -->
<a id='snippet-ShouldThrowExactlyAsync'></a>
```cs
Task<int> registerAsync(string name) => Task.FromException<int>(new ArgumentNullException(nameof(name)));
var exception = await Should.ThrowExactlyAsync<ArgumentNullException>(() => registerAsync(null!));
exception.ParamName.ShouldBe("name");
```
<sup><a href='/src/Shouldly.Tests/ShouldThrowExactly/FuncOfTaskScenarioAsync.cs#L45-L50' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldThrowExactlyAsync' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->
