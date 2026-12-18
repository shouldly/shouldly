namespace Shouldly.Tests.ShouldNotContain.Span;

public class ReadOnlySpanScenario
{
    [Fact]
    public void ReadOnlySpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2, 3, 4, 5];
            target.ShouldNotContain(3, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> target = [1, 2, 3, 4, 5];
        target.ShouldNotContain(7);
    }
}
