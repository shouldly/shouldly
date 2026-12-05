# ShouldBeAssignableTo

<!-- snippet: ShouldBeAssignableToExamples.ShouldBeAssignableTo.codeSample.approved.cs -->
<a id='snippet-ShouldBeAssignableToExamples.ShouldBeAssignableTo.codeSample.approved.cs'></a>
```cs
var theSimpsonsDog = new Person { Name = "Santas little helper" };
theSimpsonsDog.ShouldBeAssignableTo<Pet>();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldBeAssignableToExamples.ShouldBeAssignableTo.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldBeAssignableToExamples.ShouldBeAssignableTo.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldBeAssignableToExamples.ShouldBeAssignableTo.exceptionText.approved.txt -->
```
theSimpsonsDog
    should be assignable to
Simpsons.Pet
    but was
Simpsons.Person
```
<!-- endInclude -->

## Union types

A C# 15 union is assignable to a type when what it holds is, as a type pattern on it tests, or when the union itself is. When the check matches what the union holds, `ShouldBeAssignableTo` returns that:

```cs
Pet pet = new Cat("Tom");
pet.ShouldBeAssignableTo<Cat>()!.Name.ShouldBe("Tom"); // passes
pet.ShouldBeAssignableTo<IEquatable<Cat>>();           // passes
pet.ShouldNotBeAssignableTo<Cat>();                    // fails
```

See [union types in `ShouldBe`](shouldBe.md#union-types).
