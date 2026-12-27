namespace Shouldly.Tests.ShouldContain.Span;

public class SpanScenario
{
    [Fact]
    public void SpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            Span<int> target = stackalloc int[] { 1, 2, 3, 4, 5 };
            target.ShouldContain(6, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        Span<int> target = stackalloc int[] { 1, 2, 3, 4, 5 };
        target.ShouldContain(3);
    }
}
