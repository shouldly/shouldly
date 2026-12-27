namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// A <see cref="string"/> is an atomic value, not a collection of characters: comparing a string with a non-string
/// (such as a <c>char[]</c>, a <c>HashSet&lt;char&gt;</c> or an empty dictionary) never falls through to enumerating
/// characters, matching <c>ShouldBeEquivalentTo</c>. An assertion on two sequences of characters does walk it: that
/// is what the caller asked to compare.
/// </summary>
public class AtomicStringScenarios
{
    [Fact]
    public void EmptyStringIsNotEqualToEmptyCollections()
    {
        ((object)"").ShouldNotBe(new Dictionary<string, int>());
        ((object)new Dictionary<string, int>()).ShouldNotBe("");
        ((object)"").ShouldNotBe(Array.Empty<int>());
        ((object)Array.Empty<int>()).ShouldNotBe("");
        ((object)"").ShouldNotBe(Array.Empty<char>());
        ((object)Array.Empty<char>()).ShouldNotBe("");
        ((object)"").ShouldNotBe(new HashSet<char>());
        "".ShouldNotBe<IEnumerable<char>>(Array.Empty<char>());

        Should.Throw<ShouldAssertException>(() => ((object)"").ShouldBe(new Dictionary<string, int>()));
        Should.Throw<ShouldAssertException>(() => ((object)"").ShouldBe(Array.Empty<int>()));
        Should.Throw<ShouldAssertException>(() => ((object)"").ShouldBe(Array.Empty<char>()));
    }

    [Fact]
    public void NonEmptyStringIsNotEqualToCharCollections()
    {
        ((object)"ab").ShouldNotBe(new[] { 'a', 'b' });
        ((object)new[] { 'a', 'b' }).ShouldNotBe("ab");
        ((object)"ab").ShouldNotBe(new HashSet<char> { 'b', 'a' });
        ((object)new HashSet<char> { 'b', 'a' }).ShouldNotBe("ab");

        Should.Throw<ShouldAssertException>(() => ((object)"ab").ShouldBe(new[] { 'a', 'b' }));
        Should.Throw<ShouldAssertException>(() => ((object)"ab").ShouldBe(new HashSet<char> { 'b', 'a' }));
    }

    [Fact]
    public void AStringComparedAsASequenceOfCharactersIsWalked()
    {
        new[] { 'a', 'b' }.ShouldBe("ab");
        ((IEnumerable<char>)"ab").ShouldBe(['a', 'b']);
        "".ShouldBe(Array.Empty<char>());
        new[] { 'a', 'b' }.ShouldNotBe("ba");
        new[] { 'a', 'b' }.ShouldNotBe("abc");
        Should.Throw<ShouldAssertException>(() => new[] { 'a', 'b' }.ShouldNotBe("ab"));

        // In any order when asked, and against a set, which has none.
        new[] { 'b', 'a' }.ShouldBe("ab", ignoreOrder: true);
        new HashSet<char> { 'b', 'a' }.ShouldBe("ab");
        new HashSet<char> { 'b', 'a' }.ShouldBe("ab", System.Collections.Generic.EqualityComparer<char>.Default);
    }

    [Fact]
    public void AStringComparedAsASequenceOfCharactersShouldFail() =>
        Verify.ShouldFail(() =>
            new[] { 'a', 'b' }.ShouldBe("ac", "Some additional context"));

    [Fact]
    public void ASetComparedWithAStringShouldFail() =>
        Verify.ShouldFail(() =>
            new HashSet<char> { 'a', 'b' }.ShouldBe("ac", "Some additional context"));

    [Fact]
    public void TwoStringsTypedAsEnumerableOfCharStillCompareAsStrings()
    {
        ((IEnumerable<char>)"ab").ShouldBe("ab");
        ((IEnumerable<char>)"ab").ShouldNotBe("ba");
    }

    [Fact]
    public void NestedAndMembershipComparisonsTreatStringAsAtomic()
    {
        new object[] { "" }.ShouldNotBe([Array.Empty<int>()]);
        new object[] { "ab" }.ShouldNotContain(new[] { 'a', 'b' });
        new object[] { new[] { 'a', 'b' } }.ShouldNotContain("ab");
    }

    [Fact]
    public void ExpectedTypeDefiningEqualsAgainstStringStillDecides()
    {
        // When expected is a custom type whose Equals accepts a string, OwnEquality still calls expected.Equals(actual).
        ((object)"abc").ShouldBe(new StringWrapper("abc"));
        ((object)"xyz").ShouldNotBe(new StringWrapper("abc"));
        // Calling Equals on the expected string returns false.
        ((object)new StringWrapper("abc")).ShouldNotBe("abc");
    }

    [Fact]
    public void ExpectedCollectionDefiningEqualsAgainstStringStillDecides()
    {
        // Microsoft.Extensions.Primitives.StringValues is such a collection: a list of strings that defines when it
        // equals a single one. Not walking the string leaves the decision to it, as to any other expected type.
        ((object)"abc").ShouldBe(new StringList("abc"));
        ((object)"xyz").ShouldNotBe(new StringList("abc"));
        ((object)"abc").ShouldNotBe(new StringList("abc", "def"));
    }

    private sealed class StringList(params string[] values) : List<string>(values), IEquatable<string>
    {
        public bool Equals(string? other) => Count == 1 && this[0] == other;

        public override bool Equals(object? obj) => obj is string other ? Equals(other) : ReferenceEquals(this, obj);

        public override int GetHashCode() => Count;
    }

    private sealed class StringWrapper(string value)
    {
        public override bool Equals(object? obj) =>
            obj is string s ? string.Equals(value, s, StringComparison.Ordinal) : ReferenceEquals(this, obj);

        public override int GetHashCode() => value.GetHashCode();
    }
}
