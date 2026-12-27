namespace Shouldly.Tests.ShouldNotBeEmpty.Span;

public class SpanScenario
{
    [Fact]
    public void SpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            var target = ReadOnlySpan<int>.Empty;
            target.ShouldNotBeEmpty("Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> target = [1];
        target.ShouldNotBeEmpty();

        Span<int> mutable = [1];
        mutable.ShouldNotBeEmpty();
    }
}
