namespace Shouldly.Tests.ShouldContain.Span;

public class ReadOnlySpanScenario
{
    [Fact]
    public void ReadOnlySpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2, 3, 4, 5];
            target.ShouldContain(6, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> target = [1, 2, 3, 4, 5];
        target.ShouldContain(3);
    }
}
