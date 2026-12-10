namespace Shouldly.Tests.ShouldHaveSingleItem.Span;

public class SpanScenario
{
    [Fact]
    public void SpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2];
            target.ShouldHaveSingleItem("Some additional context");
        });
    }

    [Fact]
    public void EmptySpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            var target = ReadOnlySpan<int>.Empty;
            target.ShouldHaveSingleItem("Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> target = [1];
        target.ShouldHaveSingleItem().ShouldBe(1);

        Span<string> mutable = ["only"];
        mutable.ShouldHaveSingleItem().ShouldBe("only");
    }
}
