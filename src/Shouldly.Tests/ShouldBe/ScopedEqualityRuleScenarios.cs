using System.Collections.Immutable;
using System.Collections.Specialized;
using System.Net;
using System.Text;
using Newtonsoft.Json.Linq;
using Shouldly.Internals;
using Shouldly.Tests.ShouldBe.EnumerableType;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// Equality rules for types too common to register for the whole test run (<see cref="string"/>, <see cref="char"/>),
/// or that need a rule which would throw if handed the wrong value. Each test registers its rule only while it runs,
/// alone, in <see cref="GlobalConfigCollection"/>.
/// </summary>
[Collection(GlobalConfigCollection.Name)]
public class ScopedEqualityRuleScenarios
{
    [Fact]
    public void StringShouldBeHonoursARuleWithoutOptions()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<string>(StringComparer.OrdinalIgnoreCase);

        "a".ShouldBe("A");
        "a".ShouldNotBe("b");
        Should.Throw<ShouldAssertException>(() => "a".ShouldBe("b"));
        Should.Throw<ShouldAssertException>(() => "a".ShouldNotBe("A"));
    }

    [Fact]
    public void StringShouldBeOptionsTakePrecedenceOverARule()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<string>(StringComparer.OrdinalIgnoreCase);

        Should.Throw<ShouldAssertException>(() => "a".ShouldBe("A", StringCompareShould.IgnoreLineEndings));
    }

    [Fact]
    public void ARuleForNameValueCollectionDecidesWhole()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<NameValueCollection>((expected, actual) => expected["id"] == actual["id"]);

        var actual = new NameValueCollection { { "id", "1" }, { "a", "x" } };
        var same = new WebHeaderCollection { { "ID", "1" } };
        var different = new NameValueCollection { { "id", "2" }, { "a", "x" } };

        actual.ShouldBe(same);
        actual.ShouldBeEquivalentTo(same);
        new[] { actual }.ShouldBe([same]);
        Should.Throw<ShouldAssertException>(() => actual.ShouldBe(different));
        Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(different));
    }

    // As for any sequence, a rule for the whole has no say when the order of its elements is ignored, so it mustn't have
    // one in the failure message either.
    [Fact]
    public void IgnoringOrderComparesTheEntriesOfANameValueCollectionWhateverItsRuleSays()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<NameValueCollection>((_, _) => true);

        IEnumerable<string?> actual = new NameValueCollectionScenario.KeySequence { { "a", "1" } };
        var expected = new NameValueCollectionScenario.KeySequence { { "a", "2" } };

        actual.ShouldBe(expected);
        Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected, ignoreOrder: true))
            .Message.ShouldContain("""["a"] should be ["2"] but was ["1"]""");
    }

    [Fact]
    public void ARuleForStringComparesTheKeysAndValuesOfANameValueCollection()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<string>(StringComparer.OrdinalIgnoreCase);

        new NameValueCollection { { "a", "x" } }.ShouldBe(new NameValueCollection { { "A", "X" } });
        new NameValueCollection { { "a", "x" } }.ShouldBeEquivalentTo(new NameValueCollection { { "A", "X" } });
        new NameValueCollection { { "a", "x" } }.ShouldNotBe(new NameValueCollection { { "A", "Y" } });
    }

    [Fact]
    public void PrimitiveMemoryHonoursARule()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<char>((expected, actual) =>
            char.ToUpperInvariant(expected) == char.ToUpperInvariant(actual));

        new Memory<char>("ab".ToCharArray()).ShouldBe(new Memory<char>("AB".ToCharArray()));
        new ReadOnlyMemory<char>("ab".ToCharArray()).ShouldBe(new ReadOnlyMemory<char>("AB".ToCharArray()));
        Should.Throw<ShouldAssertException>(() =>
            new Memory<char>("ab".ToCharArray()).ShouldNotBe(new Memory<char>("AB".ToCharArray())));
    }

    [Fact]
    public void MemoriesInATypedSequenceHonourAnElementRule()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<char>((expected, actual) =>
            char.ToUpperInvariant(expected) == char.ToUpperInvariant(actual));

        new List<Memory<char>> { "a".ToCharArray() }.ShouldBe(["A".ToCharArray()]);
        new List<ReadOnlyMemory<char>> { "a".ToCharArray() }.ShouldBe(["A".ToCharArray()]);
    }

    [Fact]
    public void MemoryShouldBeHonoursARuleForTheMemoryItself()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<Memory<int>>((expected, actual) => expected.Length == actual.Length);
        ShouldlyConfiguration.UseEquality<ReadOnlyMemory<int>>((expected, actual) => expected.Length == actual.Length);

        new Memory<int>([1]).ShouldBe(new Memory<int>([2]));
        new ReadOnlyMemory<int>([1]).ShouldBe(new ReadOnlyMemory<int>([2]));
        new List<Memory<int>> { new([1]) }.ShouldBe([new Memory<int>([2])]);
        Should.Throw<ShouldAssertException>(() => new Memory<int>([1]).ShouldNotBe(new Memory<int>([2])));
        Should.Throw<ShouldAssertException>(() => new ReadOnlyMemory<int>([1]).ShouldNotBe(new ReadOnlyMemory<int>([2])));
        Should.Throw<ShouldAssertException>(() => new Memory<int>([1]).ShouldBe(new Memory<int>([1, 2])));
    }

    [Fact]
    public void SpanShouldBeHonoursARuleForItsElementsArray()
    {
        // A span is compared as the array of its elements, as its failure message shows it, so a rule that covers
        // that array decides, as it does for the array itself.
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<IEnumerable<int>>((expected, actual) => expected.Count() == actual.Count());

        new[] { 1 }.ShouldBe([2]);
        new ReadOnlySpan<int>([1]).ShouldBe([2]);
        new Span<int>([1]).ShouldBe(new Span<int>([2]));
        Should.Throw<ShouldAssertException>(() => new ReadOnlySpan<int>([1]).ShouldNotBe([2]));
        Should.Throw<ShouldAssertException>(() => new ReadOnlySpan<int>([1]).ShouldBe([1, 2]));
    }

    // System.Text.Json's values are compared as JSON without a rule. One registered for them decides instead.
    [Fact]
    public void ARuleForJsonDecidesBeforeShouldlyComparesItAsJson()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<System.Text.Json.Nodes.JsonNode>((expected, actual) =>
            expected.GetValueKind() == actual.GetValueKind());

        System.Text.Json.Nodes.JsonNode.Parse("""{"a":1}""")!.ShouldBe(System.Text.Json.Nodes.JsonNode.Parse("""{"b":2}""")!);
        System.Text.Json.Nodes.JsonNode.Parse("""{"a":1}""")!.ShouldNotBe(System.Text.Json.Nodes.JsonNode.Parse("[1]")!);
    }

    [Fact]
    public void KeyValuePairNeverHandsARuleANullEquivalentValue()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        // Reading Length throws on a default ImmutableArray<T>, so this rule fails if it is called with one.
        ShouldlyConfiguration.UseEquality<ImmutableArray<int>>((expected, actual) => expected.Length == actual.Length);

        var withDefault = new Dictionary<string, ImmutableArray<int>> { ["k"] = default };

        withDefault.ShouldBe(new Dictionary<string, ImmutableArray<int>> { ["k"] = default });
        Should.Throw<ShouldAssertException>(() =>
            withDefault.ShouldBe(new Dictionary<string, ImmutableArray<int>> { ["k"] = [1] }));
    }

    [Fact]
    public void ShouldBeEquivalentToHonoursARuleForOpaqueTypesAndMemories()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<StringBuilder>((expected, actual) =>
            string.Equals(expected.ToString(), actual.ToString(), StringComparison.Ordinal));
        ShouldlyConfiguration.UseEquality<ReadOnlyMemory<int>>((expected, actual) =>
            expected.Length == actual.Length);

        new StringBuilder("abc").ShouldBeEquivalentTo(new StringBuilder("abc"));
        Should.Throw<ShouldAssertException>(() =>
            new StringBuilder("abc").ShouldBeEquivalentTo(new StringBuilder("xyz")));

        new ReadOnlyMemory<int>([1]).ShouldBeEquivalentTo(new ReadOnlyMemory<int>([2]));
        Should.Throw<ShouldAssertException>(() =>
            new ReadOnlyMemory<int>([1]).ShouldBeEquivalentTo(new ReadOnlyMemory<int>([1, 2])));
    }

    [Fact]
    public void ShouldlyConfigurationUseOwnEqualityAppliesAcrossAssertions()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseOwnEquality<IdEnumerable>();
        ShouldlyConfiguration.UseOwnEquality(typeof(ShouldBeEquivalentTo.ThrowingGetterScenario.Result<,>));
        ShouldlyConfiguration.UseOwnEquality(t => t == typeof(PredicateMatched));

        // Enumerable type compared by its own Equals rather than its items.
        new IdEnumerable(1, [10]).ShouldBe(new IdEnumerable(1, [20, 30]));
        new IdEnumerable(1, [10]).ShouldBeEquivalentTo(new IdEnumerable(1, [20, 30]));
        new[] { new IdEnumerable(1, [10]) }.ShouldContain(new IdEnumerable(1, [20]));
        Should.Throw<ShouldAssertException>(() =>
            new IdEnumerable(1, [10]).ShouldBe(new IdEnumerable(2, [10])));

        // Open generic Result<,> compared globally without touching throwing inactive getters.
        ShouldBeEquivalentTo.ThrowingGetterScenario.Result<int, string>.Success(42)
            .ShouldBeEquivalentTo(ShouldBeEquivalentTo.ThrowingGetterScenario.Result<int, string>.Success(42));
        Should.Throw<ShouldAssertException>(() =>
            ShouldBeEquivalentTo.ThrowingGetterScenario.Result<int, string>.Success(1)
                .ShouldBeEquivalentTo(ShouldBeEquivalentTo.ThrowingGetterScenario.Result<int, string>.Success(2)));

        // Predicate-matched type compared by its own Equals, while unrelated types keep fast paths.
        new PredicateMatched(1, "a").ShouldBeEquivalentTo(new PredicateMatched(1, "b"));
        "abc".ShouldBe("abc");
        42.ShouldBe(42);
    }

    private sealed class IdEnumerable(int id, int[] items) : IEnumerable<int>
    {
        public int Id { get; } = id;

        public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)items).GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => items.GetEnumerator();

        public override bool Equals(object? obj) => obj is IdEnumerable other && Id == other.Id;
        public override int GetHashCode() => Id;
    }

    private sealed class PredicateMatched(int id, string note)
    {
        public int Id { get; } = id;
        public string Note { get; } = note;

        public override bool Equals(object? obj) => obj is PredicateMatched other && Id == other.Id;
        public override int GetHashCode() => Id;
    }

    [Fact]
    public void ARuleForNewtonsoftJsonTokensReplacesDeepEquals()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<JToken>((expected, actual) =>
            string.Equals(expected.ToString(), actual.ToString(), StringComparison.OrdinalIgnoreCase));

        new JValue("a").ShouldBe(new JValue("A"));
        new { Payload = new JValue("a") }.ShouldBeEquivalentTo(new { Payload = new JValue("A") });
        Should.Throw<ShouldAssertException>(() => new JValue("a").ShouldBe(new JValue("b")));
    }

    [Fact]
    public void UseEqualityForJTokenFormatsTokensAsJsonText()
    {
        using var _ = EqualityRules.RestoreAfterwards();
        ShouldlyConfiguration.UseEquality<JToken>(JToken.DeepEquals);

        var message = Should.Throw<ShouldAssertException>(() =>
            JToken.Parse("""{"a":1}""").ShouldBeEquivalentTo(JToken.Parse("""{"b":1}"""))).Message;

        message.ShouldContain("""{"b":1}""");
        message.ShouldContain("""{"a":1}""");
        message.ShouldContain("the equality rule for JToken says they are not equal");
        message.ShouldNotContain("[[[] (1)]]");
    }
}
