namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// The most-derived runtime <see cref="IEquatable{T}"/> takes precedence over a static base/interface
/// <see cref="IEquatable{T}"/>, so <c>ShouldBe&lt;Base&gt;</c>, <c>ShouldBe&lt;Derived&gt;</c> and
/// <c>ShouldBe&lt;object&gt;</c> always agree. <see cref="IComparable{T}"/> defines ordering and never establishes
/// equality.
/// </summary>
public class RuntimeComparableScenarios
{
    [Fact]
    public void RuntimeEquatableTakesPrecedenceOverStaticBaseEquatable()
    {
        // Base.Equals(Base) compares only Id; Derived.Equals(Derived) compares Id and Tag.
        Base first = new Derived(1, "a");
        Base secondSameTag = new Derived(1, "a");
        Base secondDifferentTag = new Derived(1, "b");

        first.ShouldBe(secondSameTag);
        ((object)first).ShouldBe(secondSameTag);
        ((Derived)first).ShouldBe((Derived)secondSameTag);

        first.ShouldNotBe(secondDifferentTag);
        ((object)first).ShouldNotBe(secondDifferentTag);
        ((Derived)first).ShouldNotBe((Derived)secondDifferentTag);

        new List<Base> { first }.ShouldBe([secondSameTag]);
        new List<Base> { first }.ShouldNotBe([secondDifferentTag]);
        new object[] { first }.ShouldNotBe([secondDifferentTag]);
        (first, 1).ShouldNotBe((secondDifferentTag, 1));
    }

    [Fact]
    public void RuntimeEquatableCanSayEqualWhenBaseEquatableSaysUnequal()
    {
        // Judge's IEquatable<Animal> returns false while its IEquatable<Dog> returns true.
        Animal actualDog = new Dog();
        Animal actualAnimal = new Animal();
        Animal expectedJudge = new Judge();

        actualDog.ShouldBe(expectedJudge);
        ((object)actualDog).ShouldBe(expectedJudge);
        new List<Animal> { actualDog }.ShouldBe([expectedJudge]);

        actualAnimal.ShouldNotBe(expectedJudge);
        ((object)actualAnimal).ShouldNotBe(expectedJudge);
    }

    [Fact]
    public void BaseEquatableStillAppliesWhenActualIsNotDerived()
    {
        // When actual is Base (not Derived), Derived's IEquatable<Derived> does not apply, so Base's IEquatable<Base> decides.
        Base actualBase = new Base(1);
        Base expectedDerived = new Derived(1, "a");

        actualBase.ShouldBe(expectedDerived);
        ((object)actualBase).ShouldBe(expectedDerived);
        new Base(2).ShouldNotBe(expectedDerived);
        ((object)new Base(2)).ShouldNotBe(expectedDerived);
    }

    [Fact]
    public void RuntimeEquatableAtInterfaceAgreesWithObject()
    {
        ((IShape)new EquatableCircle(1)).ShouldBe(new EquatableCircle(1));
        ((IShape)new EquatableCircle(1)).ShouldNotBe(new EquatableCircle(2));
        ((object)new EquatableCircle(1)).ShouldBe(new EquatableCircle(1));
        ((object)new EquatableCircle(1)).ShouldNotBe(new EquatableCircle(2));
    }

    [Fact]
    public void ComparableOnlyDoesNotEstablishEqualityAtAnyStaticType()
    {
        ((IShape)new ComparableOnlyCircle(1)).ShouldNotBe(new ComparableOnlyCircle(1));
        ((object)new ComparableOnlyCircle(1)).ShouldNotBe(new ComparableOnlyCircle(1));
        new List<IShape> { new ComparableOnlyCircle(1) }.ShouldNotBe([new ComparableOnlyCircle(1)]);
        new List<object> { new ComparableOnlyCircle(1) }.ShouldNotBe([new ComparableOnlyCircle(1)]);
    }

    public interface IShape : IComparable<IShape>
    {
        int Radius { get; }
    }

    private sealed class ComparableOnlyCircle(int radius) : IShape
    {
        public int Radius => radius;

        public int CompareTo(IShape? other) => Radius.CompareTo(other?.Radius);
    }

#pragma warning disable CA1067 // Deliberately disagrees with object.Equals to verify IEquatable<T> dispatch.
    private sealed class EquatableCircle(int radius) : IShape, IEquatable<IShape>
    {
        public int Radius => radius;

        public int CompareTo(IShape? other) => 0;

        public bool Equals(IShape? other) => other is not null && other.Radius == Radius;
    }

    private class Base(int id) : IEquatable<Base>
    {
        public int Id => id;

        public bool Equals(Base? other) => other is not null && other.Id == Id;
    }

    private sealed class Derived(int id, string tag) : Base(id), IEquatable<Derived>
    {
        public string Tag => tag;

        public bool Equals(Derived? other) => other is not null && other.Id == Id && other.Tag == Tag;
    }

    private class Animal;

    private class Dog : Animal;

    private sealed class Judge : Dog, IEquatable<Animal>, IEquatable<Dog>
    {
        public bool Equals(Animal? other) => false;

        public bool Equals(Dog? other) => true;
    }
#pragma warning restore CA1067
}
