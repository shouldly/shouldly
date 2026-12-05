using System.Collections;

namespace Shouldly.Tests.ShouldBeSubsetOf;

/// <summary>
/// Without a comparer, <c>ShouldBeSubsetOf</c> matches elements the way <c>ShouldBe</c> compares values, rather than
/// through <c>GetHashCode</c>. See issue #1404.
/// </summary>
[Collection(GlobalConfigCollection.Name)]
public class ShouldBeEqualityScenario
{
    [Fact]
    public void EquatableElements() =>
        new List<EquatableOnly> { new(1), new(1) }.ShouldBeSubsetOf([new EquatableOnly(2), new EquatableOnly(1)]);

    [Fact]
    public void ComparableOnlyElementsAreNotEqualByCompareTo() =>
        Should.Throw<ShouldAssertException>(() => new[] { new ComparableOnly(1) }.ShouldBeSubsetOf([new ComparableOnly(1)]));

    [Fact]
    public void CrossTypeNumerics() =>
        new object[] { 1, 2L }.ShouldBeSubsetOf([2, 1L, 3]);

    [Fact]
    public void CollectionElementsAreComparedStructurally() =>
        new List<int[]> { new[] { 1 } }.ShouldBeSubsetOf([[2], [1]]);

    [Fact]
    public void FloatingPointHonoursTheDefaultTolerance()
    {
        Should.Throw<ShouldAssertException>(() => new[] { 0.1 + 0.2 }.ShouldBeSubsetOf([0.3]));

        ShouldlyConfiguration.DefaultFloatingPointTolerance = 1e-9;
        try
        {
            new[] { 0.1 + 0.2 }.ShouldBeSubsetOf([0.3]);
        }
        finally
        {
            ShouldlyConfiguration.DefaultFloatingPointTolerance = 0.0;
        }
    }

    [Fact]
    public void CallsEqualsOnExpected() =>
        Should.Throw<ShouldAssertException>(() => new Receiver[] { new Lenient() }.ShouldBeSubsetOf([new Strict()]));

    [Fact]
    public void NullElements()
    {
        new string?[] { null, "a" }.ShouldBeSubsetOf(["a", null]);
        Should.Throw<ShouldAssertException>(() => new string?[] { null }.ShouldBeSubsetOf(["a"]));
    }

    [Fact]
    public void EquatableElementScenarioShouldFail()
    {
        // Only the unmatched elements are reported, each once.
        Verify.ShouldFail(() =>
            new List<EquatableOnly> { new(1), new(2), new(3), new(2) }
                .ShouldBeSubsetOf([new EquatableOnly(1)], "Some additional context"));
    }

    [Fact]
    public void CrossTypeNumericScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
            new object[] { 1, 2L, 3 }.ShouldBeSubsetOf([1L, 2], "Some additional context"));
    }

    // Must not short-circuit via actual.Equals(expected): a broken Equals on actual cannot make a subset check pass (#1076).
    [Fact]
    public void DoesNotTrustActualEquals()
    {
        var actual = new AlwaysEqualSequence<int>([1, 2]);
        var expected = new[] { 99 };

        Should.Throw<ShouldAssertException>(() => actual.ShouldBeSubsetOf(expected));
        Should.Throw<ShouldAssertException>(() => actual.ShouldBeSubsetOf(expected, EqualityComparer<int>.Default));
    }

    [Fact]
    public void NullActualOrExpectedFailsWithShouldAssertException()
    {
        IEnumerable<int> nullSequence = null!;

        Should.Throw<ShouldAssertException>(() => nullSequence.ShouldBeSubsetOf([1]));
        Should.Throw<ShouldAssertException>(() => new[] { 1 }.ShouldBeSubsetOf(nullSequence));
        Should.Throw<ShouldAssertException>(() => nullSequence.ShouldBeSubsetOf(nullSequence));
        Should.Throw<ShouldAssertException>(() => nullSequence.ShouldBeSubsetOf([1], EqualityComparer<int>.Default));
    }

    [Fact]
    public void SameInstanceStillConsultsCustomComparer()
    {
        var items = new[] { 1, 2 };

        Should.Throw<ShouldAssertException>(() => items.ShouldBeSubsetOf(items, new AlwaysFalseComparer<int>()));
    }

#if !NETFRAMEWORK
    [Fact]
    public void SameInstanceStillConsultsRegisteredEqualityRule()
    {
        var items = new[] { new RuleTarget(1) };

        using (Shouldly.Internals.EqualityRules.RestoreAfterwards())
        {
            ShouldlyConfiguration.UseEquality<RuleTarget>((_, _) => false);
            Should.Throw<ShouldAssertException>(() => items.ShouldBeSubsetOf(items));
        }
    }
#endif

    private sealed class AlwaysEqualSequence<T>(IEnumerable<T> inner) : IEnumerable<T>
    {
        public override bool Equals(object? obj) => true;
        public override int GetHashCode() => 0;
        public IEnumerator<T> GetEnumerator() => inner.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class AlwaysFalseComparer<T> : IEqualityComparer<T>
    {
        public bool Equals(T? x, T? y) => false;
        public int GetHashCode(T obj) => 0;
    }

    private readonly struct RuleTarget(int value)
    {
        public int Value { get; } = value;
    }
}
