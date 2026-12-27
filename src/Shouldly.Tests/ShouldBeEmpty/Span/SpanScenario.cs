namespace Shouldly.Tests.ShouldBeEmpty.Span;

public class SpanScenario
{
    [Fact]
    public void SpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2];
            target.ShouldBeEmpty("Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int>.Empty.ShouldBeEmpty();
        default(ReadOnlySpan<int>).ShouldBeEmpty();
        Span<int>.Empty.ShouldBeEmpty();
        "abc".AsSpan(3).ShouldBeEmpty();
    }
}
