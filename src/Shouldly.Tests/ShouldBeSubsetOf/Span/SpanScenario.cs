namespace Shouldly.Tests.ShouldBeSubsetOf.Span;

public class SpanScenario
{
    [Fact]
    public void SpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2, 3, 4];
            target.ShouldBeSubsetOf([1, 2], "Some additional context");
        });
    }

    [Fact]
    public void ComparerScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<string> target = ["a", "B", "c"];
            target.ShouldBeSubsetOf(["A", "b"], StringComparer.OrdinalIgnoreCase, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> target = [2, 1, 2];
        target.ShouldBeSubsetOf([1, 2, 3]);
        ReadOnlySpan<int>.Empty.ShouldBeSubsetOf([1]);

        Span<string> mutable = ["a", "B"];
        mutable.ShouldBeSubsetOf(["A", "b"], StringComparer.OrdinalIgnoreCase);
    }
}
