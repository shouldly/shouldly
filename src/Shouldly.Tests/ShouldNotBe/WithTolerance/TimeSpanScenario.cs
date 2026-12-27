namespace Shouldly.Tests.ShouldNotBe.WithTolerance;

public class TimeSpanScenario
{
    [Fact]
    public void TimeSpanScenarioShouldFail()
    {
        var timeSpan = TimeSpan.FromHours(1);
        Verify.ShouldFail(() =>
            timeSpan.ShouldNotBe(timeSpan.Add(TimeSpan.FromHours(1.1d)), TimeSpan.FromHours(1.5d), "Some additional context"));
    }

    // Without a call-site expression the subject reads as the actual value, so the message goes straight to how far it
    // was from expected, which says what "but was" alone can't of a negated assertion.
    [Fact]
    public void TimeSpanScenarioWithoutSourceShouldFail()
    {
        var timeSpan = TimeSpan.FromHours(1);
        using (ShouldlyConfiguration.DisableSourceInErrors())
        {
            Verify.ShouldFail(() =>
                timeSpan.ShouldNotBe(timeSpan.Add(TimeSpan.FromHours(1.1d)), TimeSpan.FromHours(1.5d), "Some additional context", actualExpression: null));
        }
    }

    [Fact]
    public void ShouldPass()
    {
        var timeSpan = TimeSpan.FromHours(1);
        timeSpan.ShouldNotBe(timeSpan.Add(TimeSpan.FromHours(1.1d)), TimeSpan.FromHours(1));
    }
}