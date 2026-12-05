namespace Shouldly.Tests.ShouldNotBeOfType;

// A union is of the type of what it holds, as a type pattern on it tests, and still of its own type.
public class UnionScenario
{
    [Fact]
    public void UnionScenarioShouldFail()
    {
        Pet pet = new Dog("Rex");
        Verify.ShouldFail(() =>
            pet.ShouldNotBeOfType<Dog>("Some additional context"));
    }

    [Fact]
    public void OwnTypeShouldFail()
    {
        Pet pet = new Dog("Rex");
        Verify.ShouldFail(() =>
            pet.ShouldNotBeOfType<Pet>("Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        Pet pet = new Dog("Rex");
        pet.ShouldNotBeOfType<Cat>();

        Pet empty = default;
        empty.ShouldNotBeOfType<Dog>();
    }
}
