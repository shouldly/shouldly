namespace Shouldly.Tests.ShouldNotContain.Span;

public class PredicateScenario
{
    [Fact]
    public void PredicateScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2, 3, 4];
            target.ShouldNotContain(_ => _ > 2, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> target = [1, 2, 3, 4];
        target.ShouldNotContain(_ => _ > 4);

        Span<int> mutable = [1, 2, 3, 4];
        mutable.ShouldNotContain(_ => _ > 4);
    }
}
