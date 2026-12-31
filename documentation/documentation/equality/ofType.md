# BeOfType

`ShouldBeOfType` is the inverse of `ShouldNotBeOfType`.


## ShouldBeOfType

<!-- snippet: ShouldBeOfTypeExamples.ShouldBeOfType.codeSample.approved.cs -->
<a id='snippet-ShouldBeOfTypeExamples.ShouldBeOfType.codeSample.approved.cs'></a>
```cs
var theSimpsonsDog = new Cat { Name = "Santas little helper" };
theSimpsonsDog.ShouldBeOfType<Dog>();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldBeOfTypeExamples.ShouldBeOfType.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBeOfTypeExamples.ShouldBeOfType.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldBeOfTypeExamples.ShouldBeOfType.exceptionText.approved.txt -->
```
theSimpsonsDog
    should be of type
Simpsons.Dog
    but was
Simpsons.Cat
```
<!-- endInclude -->


## ShouldNotBeOfType

<!-- snippet: ShouldBeOfTypeExamples.ShouldNotBeOfType.codeSample.approved.cs -->
<a id='snippet-ShouldBeOfTypeExamples.ShouldNotBeOfType.codeSample.approved.cs'></a>
```cs
var theSimpsonsDog = new Cat { Name = "Santas little helper" };
theSimpsonsDog.ShouldNotBeOfType<Cat>();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldBeOfTypeExamples.ShouldNotBeOfType.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBeOfTypeExamples.ShouldNotBeOfType.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldBeOfTypeExamples.ShouldNotBeOfType.exceptionText.approved.txt -->
```
theSimpsonsDog
    should not be of type
Simpsons.Cat
    but was
Simpsons.Cat
```
<!-- endInclude -->

## Union types

A C# 15 union is of the type of what it holds, as a type pattern on it tests, and it is still of its own type. When the check matches what the union holds, `ShouldBeOfType` returns that:

```cs
Pet pet = new Dog("Rex");
pet.ShouldBeOfType<Dog>().Name.ShouldBe("Rex"); // passes
pet.ShouldBeOfType<Pet>();                      // passes
pet.ShouldNotBeOfType<Dog>();                   // fails
```

A failed check names the type of what the union holds, or `null` for an empty union. When `ShouldNotBeOfType` or `ShouldNotBeAssignableTo` fails on the union's own type, it names that instead. See [union types in `ShouldBe`](shouldBe.md#union-types).
