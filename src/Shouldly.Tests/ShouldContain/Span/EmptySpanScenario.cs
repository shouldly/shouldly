namespace Shouldly.Tests.ShouldContain.Span;

public class EmptySpanScenario
{
    [Fact]
    public void EmptySpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            var target = ReadOnlySpan<int>.Empty;
            target.ShouldContain(1, "Some additional context");
        });
    }
}
