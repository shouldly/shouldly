namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class EqualsOverrideScenario
{
    [Fact]
    public void ShouldFailWhenAnEqualsEqualPairMasksALaterStructurallyDifferentPair()
    {
        // First and Second are Equals-equal (same Key) but structurally different. Visited-pair
        // tracking must use reference identity: keyed on the members' own Equals/GetHashCode,
        // comparing First records the pair in a way that also "covers" Second, and the differing
        // Data on Second is silently never compared — a false pass.
        var subject = new KeyEquatableHolder
        {
            First = new KeyEquatable { Key = "k", Data = "one" },
            Second = new KeyEquatable { Key = "k", Data = "two" }
        };

        var expected = new KeyEquatableHolder
        {
            First = new KeyEquatable { Key = "k", Data = "one" },
            Second = new KeyEquatable { Key = "k", Data = "different" }
        };

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    [Fact]
    public void ShouldPassWhenEqualsEqualPairsAreAlsoStructurallyEqual()
    {
        var subject = new KeyEquatableHolder
        {
            First = new KeyEquatable { Key = "k", Data = "one" },
            Second = new KeyEquatable { Key = "k", Data = "two" }
        };

        var expected = new KeyEquatableHolder
        {
            First = new KeyEquatable { Key = "k", Data = "one" },
            Second = new KeyEquatable { Key = "k", Data = "two" }
        };

        subject.ShouldBeEquivalentTo(expected);
    }

    // A type with no public members has nothing to walk. When it defines its own equality, that is what it is
    // compared by, rather than failing the vacuous-comparison guard.
    [Fact]
    public void ShouldCompareATypeWithNoPublicMembersByItsOwnEquals()
    {
        new Opaque("a").ShouldBeEquivalentTo(new Opaque("a"));
        new { Value = new Opaque("a") }.ShouldBeEquivalentTo(new { Value = new Opaque("a") });
        new OpaqueHolder { Value = new Opaque("a") }.ShouldBeEquivalentTo(new OpaqueHolder { Value = new Opaque("a") });
        new[] { new Opaque("a") }.ShouldBeEquivalentTo(new[] { new Opaque("a") });
        new DerivedOpaque("a").ShouldBeEquivalentTo(new DerivedOpaque("a"));

        Should.Throw<ShouldAssertException>(() => new Opaque("a").ShouldBeEquivalentTo(new Opaque("b")));
        Should.Throw<ShouldAssertException>(() => new[] { new Opaque("a") }.ShouldBeEquivalentTo(new[] { new Opaque("b") }));
    }

    [Fact]
    public void ShouldCompareAStructWithNoPublicMembersByItsIEquatable()
    {
        new OpaqueInstant(1).ShouldBeEquivalentTo(new OpaqueInstant(1));
        new { When = new OpaqueInstant(1) }.ShouldBeEquivalentTo(new { When = new OpaqueInstant(1) });
        new { When = (OpaqueInstant?)new OpaqueInstant(1) }.ShouldBeEquivalentTo(new { When = (OpaqueInstant?)new OpaqueInstant(1) });

        Should.Throw<ShouldAssertException>(() => new OpaqueInstant(1).ShouldBeEquivalentTo(new OpaqueInstant(2)));
    }

    [Fact]
    public void ShouldCompareAClassWithNoPublicMembersByItsIEquatable()
    {
        new OpaqueEquatableOnly("a").ShouldBeEquivalentTo(new OpaqueEquatableOnly("a"));
        new { Value = new OpaqueEquatableOnly("a") }.ShouldBeEquivalentTo(new { Value = new OpaqueEquatableOnly("a") });
        new[] { new OpaqueEquatableOnly("a") }.ShouldBeEquivalentTo(new[] { new OpaqueEquatableOnly("a") });

        Should.Throw<ShouldAssertException>(() =>
            new OpaqueEquatableOnly("a").ShouldBeEquivalentTo(new OpaqueEquatableOnly("b")));
        Should.Throw<ShouldAssertException>(() =>
            new[] { new OpaqueEquatableOnly("a") }.ShouldBeEquivalentTo(new[] { new OpaqueEquatableOnly("b") }));

        // Calls IEquatable<T>.Equals on expected, not actual (#1076).
        Should.Throw<ShouldAssertException>(() =>
            new LenientOpaqueEquatable().ShouldBeEquivalentTo(new StrictOpaqueEquatable()));

        // LeafEquals still treats strings as atomic leaves, never equal to a char sequence.
        Should.Throw<ShouldAssertException>(() =>
            new[] { 'a', 'b' }.ShouldBeEquivalentTo("ab"));
    }

    [Fact]
    public void ShouldFailWhenAMemberWithNoPublicMembersDiffersByItsOwnEquals()
    {
        var subject = new OpaqueHolder { Value = new Opaque("a") };
        var expected = new OpaqueHolder { Value = new Opaque("b") };

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    // Equals is used only when there is nothing else to compare: a type with public members is still compared by
    // them, and one with no members and no equality of its own still trips the guard.
    [Fact]
    public void ShouldStillFailTheGuardForATypeWithNoPublicMembersAndNoEqualityOfItsOwn()
    {
        Should.Throw<ShouldAssertException>(() => new PrivateStateStruct(1).ShouldBeEquivalentTo(new PrivateStateStruct(1)))
            .Message.ShouldContain("Found no public members to compare on");
        Should.Throw<ShouldAssertException>(() => new KeyEquatable { Key = "k", Data = "one" }.ShouldBeEquivalentTo(new KeyEquatable { Key = "k", Data = "two" }))
            .Message.ShouldContain("Data");
    }

    [Fact]
    public void ShouldFailWhenTheActualValueIsADifferentTypeFromAnExpectationWithNoPublicMembers()
    {
        Should.Throw<ShouldAssertException>(() => new { Value = "a" }.ShouldBeEquivalentTo(new Opaque("a")));
    }

    // Finding the type's Equals threw AmbiguousMatchException (#1536).
    [Fact]
    public void ShouldCompareATypeWithAGenericEqualsOverload()
    {
        new Money(1).ShouldBeEquivalentTo(new Money(1));
        new { Price = new Money(1) }.ShouldBeEquivalentTo(new { Price = new Money(1) });

        Should.Throw<ShouldAssertException>(() => new Money(1).ShouldBeEquivalentTo(new Money(2)))
            .Message.ShouldContain("Amount");
    }
}

public class Money(int amount) : IEquatable<Money>
{
    public int Amount { get; } = amount;

    public bool Equals(Money? other) => other?.Amount == Amount;

    public bool Equals<TComparer>(Money? other)
        where TComparer : IEqualityComparer<Money>, new() => new TComparer().Equals(this, other!);

    public override bool Equals(object? obj) => Equals(obj as Money);

    public override int GetHashCode() => Amount;
}

public class Opaque(string value)
{
    private readonly string _value = value;

    public override bool Equals(object? obj) => obj is Opaque other && other._value == _value;

    public override int GetHashCode() => _value.GetHashCode();

    public override string ToString() => $"Opaque({_value})";
}

public class DerivedOpaque(string value) : Opaque(value);

public class OpaqueHolder
{
    public Opaque? Value { get; set; }
}

public readonly struct OpaqueInstant(long ticks) : IEquatable<OpaqueInstant>
{
    private readonly long _ticks = ticks;

    public bool Equals(OpaqueInstant other) => _ticks == other._ticks;

    public override string ToString() => $"Instant({_ticks})";
}

/// <summary>Implements <see cref="IEquatable{T}"/> without overriding <see cref="object.Equals(object)"/>.</summary>
public sealed class OpaqueEquatableOnly(string value) : IEquatable<OpaqueEquatableOnly>
{
    private readonly string _value = value;

    public bool Equals(OpaqueEquatableOnly? other) => other is not null && other._value == _value;

    public override string ToString() => $"OpaqueEquatableOnly({_value})";
}

public abstract class OpaqueEquatableReceiver : IEquatable<OpaqueEquatableReceiver>
{
    public abstract bool Equals(OpaqueEquatableReceiver? other);
}

public sealed class LenientOpaqueEquatable : OpaqueEquatableReceiver
{
    public override bool Equals(OpaqueEquatableReceiver? other) => true;
}

public sealed class StrictOpaqueEquatable : OpaqueEquatableReceiver
{
    public override bool Equals(OpaqueEquatableReceiver? other) => false;
}

public readonly struct PrivateStateStruct(int value)
{
    private readonly int _value = value;

    public override string ToString() => $"PrivateState({_value})";
}

public class KeyEquatableHolder
{
    public KeyEquatable? First { get; set; }
    public KeyEquatable? Second { get; set; }
}

/// <summary>Equality is by <see cref="Key"/> only; <see cref="Data"/> is ignored by Equals.</summary>
public class KeyEquatable
{
    public string? Key { get; set; }
    public string? Data { get; set; }

    public override bool Equals(object? obj) =>
        obj is KeyEquatable other && string.Equals(Key, other.Key, StringComparison.Ordinal);

    public override int GetHashCode() =>
        Key?.GetHashCode() ?? 0;
}
