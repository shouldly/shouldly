namespace Shouldly.Tests.ShouldBeEquivalentTo;

// A union is compared by what it holds, as ShouldBe compares it, wherever it sits in the graph.
public class UnionScenario
{
    [Fact]
    public void ShouldPassForWhatItHolds()
    {
        Pet pet = new Dog("Rex");
        pet.ShouldBeEquivalentTo(new Dog("Rex"));
        new Dog("Rex").ShouldBeEquivalentTo(pet);
    }

    [Fact]
    public void ShouldPassForAUnionMember()
    {
        var owner = new Owner("Ann", new Dog("Rex"));
        owner.ShouldBeEquivalentTo(new Owner("Ann", new Dog("Rex")));
        owner.ShouldBeEquivalentTo(new { Name = "Ann", Pet = new Dog("Rex") });
    }

    [Fact]
    public void ShouldPassForHandWrittenUnions() =>
        new Outcome(1).ShouldBeEquivalentTo(new Outcome(1));

    [Fact]
    public void ShouldFailWhenWhatAUnionMemberHoldsDiffers()
    {
        var owner = new Owner("Ann", new Dog("Rex"));
        Verify.ShouldFail(() =>
            owner.ShouldBeEquivalentTo(new Owner("Ann", new Dog("Fido")), "Some additional context"));
    }

    [Fact]
    public void ShouldFailWhenAUnionMemberIsEmpty()
    {
        var owner = new Owner("Ann", default);
        Verify.ShouldFail(() =>
            owner.ShouldBeEquivalentTo(new Owner("Ann", new Dog("Rex")), "Some additional context"));
    }

    private sealed record Owner(string Name, Pet Pet);
}
