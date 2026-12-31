namespace Shouldly.Tests.ShouldNotBeAssignableTo;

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
