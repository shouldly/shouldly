namespace Shouldly.Tests.ShouldBeAssignableTo;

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
