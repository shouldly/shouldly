namespace Shouldly.Tests.ShouldContain.Span;

public class ToleranceScenario
{
    [Fact]
    public void DoubleScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<double> target = [1.0, 2.0, 3.0];
            target.ShouldContain(1.5, 0.1, "Some additional context");
        });
    }

    [Fact]
    public void FloatScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<float> target = [1f, 2f, 3f];
            target.ShouldContain(1.5f, 0.1, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<double> doubles = [1.0, 2.0, 3.0];
        doubles.ShouldContain(1.95, 0.1);

        Span<float> floats = [1f, 2f, 3f];
        floats.ShouldContain(2.05f, 0.1);
    }
}
