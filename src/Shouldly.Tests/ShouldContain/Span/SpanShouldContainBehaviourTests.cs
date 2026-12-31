namespace Shouldly.Tests.ShouldContain.Span;

/// <summary>
/// Without a comparer, the span overloads compare elements the way <c>ShouldBe</c> compares values, as the
/// <c>IEnumerable&lt;T&gt;</c> ones do. See issue #1404.
/// </summary>
public class SpanShouldContainBehaviourTests
{
    [Fact]
    public void SpanOfCharFromAString()
    {
        "Foo".AsSpan().ShouldContain('F');
        "Foo".AsSpan().ShouldNotContain('B');
        Should.Throw<ShouldAssertException>(() => "Foo".AsSpan().ShouldContain('B'));
    }

    [Fact]
    public void EquatableElements()
    {
        ReadOnlySpan<EquatableOnly> target = [new(1), new(2)];
        target.ShouldContain(new EquatableOnly(1));
        target.ShouldNotContain(new EquatableOnly(3));
    }

    [Fact]
    public void CollectionElementsAreComparedStructurally()
    {
        ReadOnlySpan<int[]> target = [[1, 2]];
        target.ShouldContain([1, 2]);
        target.ShouldNotContain([2, 1]);
    }

    [Fact]
    public void CallsEqualsOnExpected() =>
        Should.Throw<ShouldAssertException>(() =>
        {
            ReadOnlySpan<Receiver> target = [new Lenient()];
            target.ShouldContain(new Strict());
        });

    [Fact]
    public void NullElements()
    {
        ReadOnlySpan<string?> target = ["a", null];
        target.ShouldContain((string?)null);
        Should.Throw<ShouldAssertException>(() =>
        {
            ReadOnlySpan<string?> withoutNull = ["a"];
            withoutNull.ShouldContain((string?)null);
        });
    }

    [Fact]
    public void ShouldNotContainFailsForAnElementTheComparerMatches() =>
        Should.Throw<ShouldAssertException>(() =>
        {
            Span<string> target = ["Elephant", "Lion"];
            target.ShouldNotContain("LION", StringComparer.OrdinalIgnoreCase);
        });
}
