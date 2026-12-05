namespace Shouldly.Tests.ShouldBeNull;

// A union that holds nothing counts as null, as the null pattern matches it in C#.
public class UnionScenario
{
    [Fact]
    public void ShouldPassForNullableHoldingEmptyUnion()
    {
        Pet? pet = default(Pet);
        pet.ShouldBeNull();
    }

    [Fact]
    public void ShouldPassForHandWrittenUnionHoldingNothing() =>
        new Outcome((string?)null).ShouldBeNull();

    [Fact]
    public void ShouldFailForUnionHoldingAValue()
    {
        Pet? pet = new Dog("Rex");
        Verify.ShouldFail(() =>
            pet.ShouldBeNull("Some additional context"));
    }

    [Fact]
    public void ShouldNotBeNullShouldFailForEmptyUnion()
    {
        Pet? pet = default(Pet);
        Verify.ShouldFail(() =>
            pet.ShouldNotBeNull("Some additional context"));
    }
}
