namespace Shouldly.Tests.ShouldNotBeAssignableTo;

// A union is assignable to a type when what it holds is, as a type pattern on it tests, or when the union itself is.
public class UnionScenario
{
    [Fact]
    public void UnionScenarioShouldFail()
    {
        Pet pet = new Cat("Tom");
        Verify.ShouldFail(() =>
            pet.ShouldNotBeAssignableTo<IEquatable<Cat>>("Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        Pet pet = new Cat("Tom");
        pet.ShouldNotBeAssignableTo<Dog>();
    }
}
