namespace Shouldly.Tests.ShouldAllBe.Span;

public class SpanScenario
{
    [Fact]
    public void SpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2, 3, 4];
            target.ShouldAllBe(_ => _ < 3, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> target = [1, 2, 3, 4];
        target.ShouldAllBe(_ => _ < 5);

        Span<int> mutable = [1, 2, 3, 4];
        mutable.ShouldAllBe(_ => _ < 5);

        ReadOnlySpan<int>.Empty.ShouldAllBe(_ => _ < 0);
    }
}
