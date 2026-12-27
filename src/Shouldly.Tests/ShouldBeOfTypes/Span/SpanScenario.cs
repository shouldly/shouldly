namespace Shouldly.Tests.ShouldBeOfTypes.Span;

public class SpanScenario
{
    [Fact]
    public void SpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<object> target = [1, "two", 3.0];
            target.ShouldBeOfTypes([typeof(int), typeof(string), typeof(int)], "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<object> target = [1, "two", 3.0];
        target.ShouldBeOfTypes([typeof(int), typeof(string), typeof(double)]);

        Span<object> mutable = [1, "two"];
        mutable.ShouldBeOfTypes([typeof(int), typeof(string)]);
    }
}
