namespace Shouldly.Tests.ShouldNotContain.Span;

public class SpanScenario
{
    [Fact]
    public void SpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            Span<int> target = stackalloc int[] { 1, 2, 3, 4, 5 };
            target.ShouldNotContain(3, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        Span<int> target = stackalloc int[] { 1, 2, 3, 4, 5 };
        target.ShouldNotContain(7);
    }
}
