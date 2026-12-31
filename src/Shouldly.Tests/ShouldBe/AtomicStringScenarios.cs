namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// A <see cref="string"/> is an atomic value, not a collection of characters: comparing a string with a non-string
/// (such as a <c>char[]</c>, a <c>HashSet&lt;char&gt;</c> or an empty dictionary) never falls through to enumerating
/// characters, regardless of static type, overload, or <c>ignoreOrder</c>, matching <c>ShouldBeEquivalentTo</c>.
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
        "".ShouldNotBe(Array.Empty<char>());
        "".ShouldNotBe<IEnumerable<char>>(Array.Empty<char>());

        Should.Throw<ShouldAssertException>(() => ((object)"").ShouldBe(new Dictionary<string, int>()));
        Should.Throw<ShouldAssertException>(() => ((object)"").ShouldBe(Array.Empty<int>()));
        Should.Throw<ShouldAssertException>(() => ((object)"").ShouldBe(Array.Empty<char>()));
        Should.Throw<ShouldAssertException>(() => "".ShouldBe(Array.Empty<char>()));
    }

    [Fact]
    public void NonEmptyStringIsNotEqualToCharCollections()
    {
        ((object)"ab").ShouldNotBe(new[] { 'a', 'b' });
        ((object)new[] { 'a', 'b' }).ShouldNotBe("ab");
        ((object)"ab").ShouldNotBe(new HashSet<char> { 'b', 'a' });
        ((object)new HashSet<char> { 'b', 'a' }).ShouldNotBe("ab");

        new[] { 'a', 'b' }.ShouldNotBe("ab");
        ((IEnumerable<char>)"ab").ShouldNotBe(['a', 'b']);
        new[] { 'b', 'a' }.ShouldNotBe("ab", ignoreOrder: true);
        new HashSet<char> { 'b', 'a' }.ShouldNotBe("ab");
        new HashSet<char> { 'b', 'a' }.ShouldNotBe("ab", System.Collections.Generic.EqualityComparer<char>.Default);

        Should.Throw<ShouldAssertException>(() => ((object)"ab").ShouldBe(new[] { 'a', 'b' }));
        Should.Throw<ShouldAssertException>(() => ((object)"ab").ShouldBe(new HashSet<char> { 'b', 'a' }));
        Should.Throw<ShouldAssertException>(() => new[] { 'a', 'b' }.ShouldBe("ab"));
        Should.Throw<ShouldAssertException>(() => new[] { 'b', 'a' }.ShouldBe("ab", ignoreOrder: true));
        Should.Throw<ShouldAssertException>(() => new HashSet<char> { 'b', 'a' }.ShouldBe("ab"));
        Should.Throw<ShouldAssertException>(() =>
            new HashSet<char> { 'b', 'a' }.ShouldBe("ab", System.Collections.Generic.EqualityComparer<char>.Default));
    }

    [Fact]
    public void TwoStringsTypedAsEnumerableOfCharStillCompareAsStrings()
    {
        ((IEnumerable<char>)"ab").ShouldBe("ab");
        ((IEnumerable<char>)"ab").ShouldNotBe("ba");
        ((IEnumerable<char>)"ab").ShouldBe("ba", ignoreOrder: true);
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

    [Fact]
    public void ExpectedLazyCharSequenceDefiningEqualsAgainstStringStillDecides()
    {
        // A non-collection IEnumerable<char> is wrapped in CapturedSequence during enumerable ShouldBe; falling back
        // to whole-value equality must unwrap it so the expected type's own IEquatable<string> still runs.
        ((IEnumerable<char>)"abc").ShouldBe(new LazyCharSequence("abc"));
        ((IEnumerable<char>)"xyz").ShouldNotBe(new LazyCharSequence("abc"));
        ((IEnumerable<char>)"abc").ShouldBe(new LazyCharSequence("abc"), ignoreOrder: true);
        ((IEnumerable<char>)"abc").ShouldBe(new LazyCharSequence("abc"), System.Collections.Generic.EqualityComparer<char>.Default);
    }

    private sealed class LazyCharSequence(string value) : IEnumerable<char>, IEquatable<string>
    {
        public bool Equals(string? other) => string.Equals(value, other, StringComparison.Ordinal);

        public override bool Equals(object? obj) => obj is string other ? Equals(other) : ReferenceEquals(this, obj);

        public override int GetHashCode() => value.GetHashCode();

        public IEnumerator<char> GetEnumerator() => value.GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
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
