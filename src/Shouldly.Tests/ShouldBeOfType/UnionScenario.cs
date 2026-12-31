namespace Shouldly.Tests.ShouldBeOfType;

public class UnionScenario
{
    [Fact]
    public void UnionScenarioShouldFail()
    {
        Pet pet = new Cat("Tom");
        Verify.ShouldFail(() =>
            pet.ShouldBeOfType<Dog>("Some additional context"));
    }

    [Fact]
    public void EmptyUnionShouldFail()
    {
        Pet pet = default;
        Verify.ShouldFail(() =>
            pet.ShouldBeOfType<Dog>("Some additional context"));
    }

    [Fact]
    public void ShouldNameWhatItHoldsWhenTheUnionIsAssignableToTheType()
    {
        Pet pet = new Dog("Rex");
        Verify.ShouldFail(() =>
            pet.ShouldBeOfType<object>("Some additional context"));
    }

    [Fact]
    public void ShouldNameTheTypeThatANegatedCheckMatched()
    {
        Pet pet = new Dog("Rex");
        Should.Throw<ShouldAssertException>(() => pet.ShouldNotBeOfType<Pet>())
            .Message.ShouldEndWith(typeof(Pet).FullName!);
        Should.Throw<ShouldAssertException>(() => pet.ShouldNotBeAssignableTo<ValueType>())
            .Message.ShouldEndWith(typeof(Pet).FullName!);
        Should.Throw<ShouldAssertException>(() => pet.ShouldNotBeOfType<Dog>())
            .Message.ShouldEndWith(typeof(Dog).FullName!);
    }

    [Fact]
    public void ShouldPassForWhatItHolds()
    {
        Pet pet = new Dog("Rex");
        pet.ShouldBeOfType<Dog>().Name.ShouldBe("Rex");
        pet.ShouldBeOfType(typeof(Dog));
    }

    [Fact]
    public void ShouldPassForAValueTypeItHolds()
    {
        IdOrName id = 42;
        id.ShouldBeOfType<int>().ShouldBe(42);
    }

    [Fact]
    public void ShouldPassForItsOwnType()
    {
        Pet pet = new Dog("Rex");
        pet.ShouldBeOfType<Pet>().Value.ShouldBe(new Dog("Rex"));
    }

    [Fact]
    public void ShouldPassForAHandWrittenUnion() =>
        new Outcome("done").ShouldBeOfType<string>().ShouldBe("done");

    [Fact]
    public void ShouldNotReadThroughATypeThatIsNotAUnion()
    {
        var boxed = new Boxed("text");
        Should.Throw<ShouldAssertException>(() => boxed.ShouldBeOfType<string>());
    }
}
