namespace Shouldly.Tests.ShouldBeAssignableTo;

// A union is assignable to a type when what it holds is, as a type pattern on it tests, or when the union itself is.
public class UnionScenario
{
    [Fact]
    public void UnionScenarioShouldFail()
    {
        Pet pet = new Cat("Tom");
        Verify.ShouldFail(() =>
            pet.ShouldBeAssignableTo<Dog>("Some additional context"));
    }

    [Fact]
    public void ShouldPassForWhatItHolds()
    {
        Pet pet = new Cat("Tom");
        pet.ShouldBeAssignableTo<Cat>()!.Name.ShouldBe("Tom");
        pet.ShouldBeAssignableTo<IEquatable<Cat>>();
    }

    [Fact]
    public void ShouldPassForItsOwnType()
    {
        Pet pet = new Cat("Tom");
        pet.ShouldBeAssignableTo<Pet>().Value.ShouldBe(new Cat("Tom"));
    }
}
