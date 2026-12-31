namespace Shouldly.Tests.ShouldBe;

// A union is compared, and shown in a failure message, as what it holds, the way C# matches patterns on it. An
// equality rule for the union's own type decides before that.
public class UnionScenarios
{
    [Fact]
    public void UnionScenarioShouldFail()
    {
        Pet pet = new Dog("Rex");
        Verify.ShouldFail(() =>
            pet.ShouldBe(new Dog("Fido"), "Some additional context"));
    }

    [Fact]
    public void ValueTypeUnionShouldFail()
    {
        IdOrName id = 42;
        Verify.ShouldFail(() =>
            id.ShouldBe(43, "Some additional context"));
    }

    [Fact]
    public void EmptyUnionShouldFail()
    {
        Pet pet = default;
        Verify.ShouldFail(() =>
            pet.ShouldBe(new Dog("Rex"), "Some additional context"));
    }

    [Fact]
    public void ShouldPassForUnionsHoldingEqualValues()
    {
        Pet pet = new Dog("Rex");
        pet.ShouldBe(new Dog("Rex"));
        default(Pet).ShouldBe(default(Pet));
    }

    [Fact]
    public void ShouldPassAgainstWhatItHolds()
    {
        object pet = (Pet)new Dog("Rex");
        pet.ShouldBe(new Dog("Rex"));
        new Dog("Rex").ShouldBe<object>(pet);
    }

    [Fact]
    public void ShouldCompareWhatItHoldsByShouldlysRules()
    {
        // Numbers of different types compare by value, as they do outside a union.
        object id = (IdOrName)42;
        id.ShouldBe(42L);
    }

    [Fact]
    public void ShouldPassForAHandWrittenUnionComparedByWhatItHolds() =>
        new Outcome("done").ShouldBe(new Outcome("done"));

    [Fact]
    public void ShouldPassForSequencesOfUnions()
    {
        List<Pet> pets = [new Dog("Rex"), new Cat("Tom")];
        pets.ShouldBe([new Dog("Rex"), new Cat("Tom")]);
    }

    [Fact]
    public void ShouldLetARuleForTheUnionDecide()
    {
        Label label = "ABC";
        label.ShouldBe("abc");
    }

    [Fact]
    public void ShouldCompareWhatItHoldsWhateverItsOwnEqualsSays() =>
        new Batch([1, 2]).ShouldBe(new Batch([1, 2]));

#if NET
    [Fact]
    public void ShouldReadAUnionByTheMembersItNests() =>
        new Reading<int>(42).ShouldBe<object>(42);
#endif

    [Fact]
    public void ShouldPassForAUnionInAUnion()
    {
        Guest guest = (Pet)new Dog("Rex");
        guest.ShouldBe<object>(new Dog("Rex"));
    }

    [Fact]
    public void ShouldCompareWhatAUnionHoldsWhenItIsASequenceToo()
    {
        new Tagged("a", 1, 2).ShouldBe(new Tagged("a", 3));
        Should.Throw<ShouldAssertException>(() => new Tagged("a", 1).ShouldBe(new Tagged("b", 1)));
    }

    [Fact]
    public void ShouldShowWhatAUnionHoldsWhenItIsASequenceToo()
    {
        var tagged = new Tagged(new[] { 1 }, 2);
        Verify.ShouldFail(() =>
            tagged.ShouldBe<object>(new[] { 2 }, "Some additional context"));
    }

    [Fact]
    public void ShouldShowAUnionThatHoldsItself()
    {
        var loop = new Loop("a");
        Should.Throw<ShouldAssertException>(() => loop.ShouldBeNull())
            .Message.ShouldContain("...");
    }
}
