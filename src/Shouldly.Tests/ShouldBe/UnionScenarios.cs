namespace Shouldly.Tests.ShouldBe;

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
    public void ShouldCompareWhatAUnionHoldsWhenIgnoringOrder()
    {
        new Tagged("a", 1).ShouldBe(new Tagged("a", 2), ignoreOrder: true);
        new Tagged("a", 1).ShouldNotBe(new Tagged("b", 1), ignoreOrder: true);
        new Tagged(new[] { 1, 2 }, 1).ShouldBe(new Tagged(new[] { 2, 1 }, 2), ignoreOrder: true);
        new Tagged((Outcome)new("a"), 1).ShouldBe(new Tagged("a", 2), ignoreOrder: true);
        Should.Throw<ShouldAssertException>(() =>
            new Tagged(new[] { 1, 2 }, 1).ShouldNotBe(new Tagged(new[] { 2, 1 }, 2), ignoreOrder: true));
    }

    [Fact]
    public void ShouldCompareXmlThatAUnionHoldsWholeWhenIgnoringOrder()
    {
        new Tagged(Xml("<a>x</a>"), 1).ShouldBe(new Tagged(Xml("<a>x</a>"), 2), ignoreOrder: true);
        Should.Throw<ShouldAssertException>(() =>
            new Tagged(Xml("<a>x</a>"), 1).ShouldBe(new Tagged(Xml("<b>x</b>"), 1), ignoreOrder: true));

        static System.Xml.XmlElement Xml(string xml)
        {
            var document = new System.Xml.XmlDocument();
            document.LoadXml(xml);
            return document.DocumentElement!;
        }
    }

    [Fact]
    public void ShouldReadASequenceThatTwoUnionsHoldOnceWhenIgnoringOrder()
    {
        var items = new SinglePass<int>(1, 2);
        new Tagged(items, 1).ShouldBe(new Tagged(items, 2), ignoreOrder: true);
    }

    [Fact]
    public void ShouldShowWhatAUnionHoldsWhenIgnoringOrder()
    {
        var tagged = new Tagged("a", 1);
        Verify.ShouldFail(() =>
            tagged.ShouldBe(new Tagged("b", 2), ignoreOrder: true, "Some additional context"));
    }

    [Fact]
    public void ShouldShowTheHeldItemsThatAreMissingWhenIgnoringOrder()
    {
        var tagged = new Tagged(new[] { 1, 2 }, 5);
        Verify.ShouldFail(() =>
            tagged.ShouldBe(new Tagged(new[] { 3, 1 }, 5), ignoreOrder: true, "Some additional context"));
    }

    [Fact]
    public void ShouldTreatAUnionAsNullWhenWhatItHoldsIs()
    {
        object guest = (Guest)default(Pet);
        guest.ShouldBe(default(Pet));
        guest.ShouldBe(null);
        guest.ShouldBeNull();
#if NET
        object items = new Tagged(default(System.Collections.Immutable.ImmutableArray<int>));
        items.ShouldBe(default(System.Collections.Immutable.ImmutableArray<int>));
#endif
    }

    [Fact]
    public void ShouldShowAUnionThatHoldsItself()
    {
        var loop = new Loop("a");
        Should.Throw<ShouldAssertException>(() => loop.ShouldBeNull())
            .Message.ShouldContain("...");
    }
}
