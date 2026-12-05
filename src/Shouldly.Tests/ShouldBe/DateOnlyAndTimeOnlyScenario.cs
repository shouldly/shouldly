#if NET6_0_OR_GREATER

namespace Shouldly.Tests.ShouldBe;

public class DateOnlyAndTimeOnlyScenario
{
    [Fact]
    [UseCulture("de-DE")]
    public void DateOnlyUsesRoundTripFormatRegardlessOfCulture()
    {
        var date = new DateOnly(2024, 6, 15);

        Verify.ShouldFail(() =>
            date.ShouldBe(new DateOnly(2024, 6, 16), "Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void TimeOnlyPreservesSecondsAndSubseconds()
    {
        var time = new TimeOnly(14, 30, 45, 123);

        Verify.ShouldFail(() =>
            time.ShouldBe(new TimeOnly(14, 30, 45, 456), "Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void TimeOnlyDifferingOnlyInSecondsFormatsDistinctly()
    {
        var actual = new TimeOnly(9, 15, 10);
        var expected = new TimeOnly(9, 15, 20);

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        message.ShouldContain("09:15:10.0000000");
        message.ShouldContain("09:15:20.0000000");
    }
}

#endif
