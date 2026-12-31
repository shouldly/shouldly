namespace Shouldly.Tests.ShouldBeEquivalentTo;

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

    [Fact]
    public void ShouldCompareWhatUnionsInACollectionHold()
    {
        List<Pet> pets = [new Dog("Rex"), new Cat("Tom")];
        pets.ShouldBeEquivalentTo(new List<Pet> { new Dog("Rex"), new Cat("Tom") });
        Should.Throw<ShouldAssertException>(() =>
            pets.ShouldBeEquivalentTo(new List<Pet> { new Dog("Rex"), new Cat("Kit") }));
    }

    [Fact]
    public void ShouldCompareAPrivateUnionOfPrivateTypes()
    {
        Shape shape = new Circle { Radius = 1 };
        shape.ShouldBeEquivalentTo((Shape)new Circle { Radius = 1 });
        Should.Throw<ShouldAssertException>(() => shape.ShouldBeEquivalentTo((Shape)new Circle { Radius = 2 }));
        Should.Throw<ShouldAssertException>(() => shape.ShouldBeEquivalentTo((Shape)new Square { Side = 1 }));
    }

    [Fact]
    public void ShouldCompareAUnionInAUnion()
    {
        Guest guest = (Pet)new Dog("Rex");
        guest.ShouldBeEquivalentTo((Guest)(Pet)new Dog("Rex"));
        Should.Throw<ShouldAssertException>(() => guest.ShouldBeEquivalentTo((Guest)(Pet)new Dog("Fido")));
    }

    [Fact]
    public void ShouldTreatAUnionAsNullWhenWhatItHoldsIs()
    {
        object guest = (Guest)default(Pet);
        guest.ShouldBeEquivalentTo(default(Pet));
        guest.ShouldBeEquivalentTo(null);
        Should.Throw<ShouldAssertException>(() => guest.ShouldBeEquivalentTo((Pet)new Dog("Rex")));
    }

    [Fact]
    public void ShouldStopAtAUnionThatHoldsItself() =>
        Should.Throw<ShouldAssertException>(() => new Loop("a").ShouldBeEquivalentTo(new Loop("a")))
            .Message.ShouldContain("Stopped comparing at");

    private sealed record Owner(string Name, Pet Pet);

    private union Shape(Circle, Square);

    private sealed class Circle
    {
        public int Radius { get; set; }
    }

    private sealed class Square
    {
        public int Side { get; set; }
    }
}
