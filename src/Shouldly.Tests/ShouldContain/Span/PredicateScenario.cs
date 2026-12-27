namespace Shouldly.Tests.ShouldContain.Span;

public class PredicateScenario
{
    [Fact]
    public void PredicateScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2, 3];
            target.ShouldContain(_ => _ > 4, "Some additional context");
        });
    }

    [Fact]
    public void PredicateWithCountScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2, 3];
            target.ShouldContain(_ => _ < 3, 1, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> target = [1, 2, 3];
        target.ShouldContain(_ => _ < 3);
        target.ShouldContain(_ => _ < 3, 2);

        Span<int> mutable = [1, 2, 3];
        mutable.ShouldContain(_ => _ < 3);
        mutable.ShouldContain(_ => _ < 3, 2);
    }
}
