using System.Collections.Immutable;

namespace Shouldly.Tests.ShouldBe;

// Default ImmutableArray<T> wraps a null array and throws InvalidOperationException on enumeration;
// every enumerable assertion must normalize it rather than leaking InvalidOperationException.
public class DefaultImmutableArrayEnumerableScenarios
{
    private static readonly ImmutableArray<int> DefaultInts = default;
    private static readonly ImmutableArray<double> DefaultDoubles = default;
    private static readonly ImmutableArray<float> DefaultFloats = default;

    [Fact]
    public void ShouldContainFailsCleanlyForDefaultImmutableArray()
    {
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldContain(1))
            .Message.ShouldContain("null");
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldContain(1, EqualityComparer<int>.Default))
            .Message.ShouldContain("null");
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldContain(x => x > 0));
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldContain(x => x > 0, 1));
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldContain(x => x > 0, 0));
        Should.Throw<ShouldAssertException>(() => DefaultDoubles.ShouldContain(1.0, 0.1))
            .Message.ShouldContain("null");
        Should.Throw<ShouldAssertException>(() => DefaultFloats.ShouldContain(1.0f, 0.1))
            .Message.ShouldContain("null");
    }

    [Fact]
    public void ShouldNotContainPassesForDefaultImmutableArray()
    {
        DefaultInts.ShouldNotContain(1);
        DefaultInts.ShouldNotContain(1, EqualityComparer<int>.Default);
        DefaultInts.ShouldNotContain(x => x > 0);
    }

    [Fact]
    public void ShouldAllBeFailsCleanlyForDefaultImmutableArray()
    {
        var ex = Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldAllBe(x => x > 0));
        ex.Message.ShouldContain("but was");
        ex.Message.ShouldContain("null");
    }

    [Fact]
    public void ShouldBeUniqueFailsCleanlyForDefaultImmutableArray()
    {
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldBeUnique())
            .Message.ShouldContain("should be unique but was");
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldBeUnique(EqualityComparer<int>.Default))
            .Message.ShouldContain("should be unique but was");
    }

    [Fact]
    public void ShouldBeSubsetOfFailsCleanlyForDefaultImmutableArray()
    {
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldBeSubsetOf([1, 2]))
            .Message.ShouldContain("null");
        Should.Throw<ShouldAssertException>(() => new[] { 1, 2 }.ShouldBeSubsetOf(DefaultInts))
            .Message.ShouldContain("null");
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldBeSubsetOf(DefaultInts))
            .Message.ShouldContain("null");

        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldBeSubsetOf([1, 2], EqualityComparer<int>.Default))
            .Message.ShouldContain("null");
        Should.Throw<ShouldAssertException>(() => new[] { 1, 2 }.ShouldBeSubsetOf(DefaultInts, EqualityComparer<int>.Default))
            .Message.ShouldContain("null");
    }

    [Fact]
    public void ShouldBeInOrderFailsCleanlyForDefaultImmutableArray()
    {
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldBeInOrder())
            .Message.ShouldContain("should be in ascending order but was");
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldBeInOrder(SortDirection.Descending))
            .Message.ShouldContain("should be in descending order but was");
        Should.Throw<ShouldAssertException>(() => DefaultInts.ShouldBeInOrder(SortDirection.Ascending, Comparer<int>.Default))
            .Message.ShouldContain("should be in ascending order but was");
    }
}
