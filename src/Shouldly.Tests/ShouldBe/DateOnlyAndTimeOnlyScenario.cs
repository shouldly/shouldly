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
    public void TimeOnlyPreservesSecondsAndSubseconds()
    {
        var time = new TimeOnly(14, 30, 45, 123);

        Verify.ShouldFail(() =>
            time.ShouldBe(new TimeOnly(14, 30, 45, 456), "Some additional context"));
    }

    [Fact]
    public void TimeOnlyDifferingOnlyInSecondsFormatsDistinctly()
    {
        var actual = new TimeOnly(9, 15, 10);
        var expected = new TimeOnly(9, 15, 20);

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        message.ShouldContain("09:15:10.0000000");
        message.ShouldContain("09:15:20.0000000");
    }

    // In en-GB both times' own ToString is "14:30", which is also how each of them starts in the message.
    [Fact]
    [UseCulture("en-GB")]
    public void TimesThatReadDifferentlyAreNotExplainedInACultureWithA24HourClock()
    {
        var time = new TimeOnly(14, 30, 45);

        var message = Should.Throw<ShouldAssertException>(() => time.ShouldBe(new TimeOnly(14, 30, 46))).Message;

        message.ShouldBe(
            """
            time
                should be
            14:30:46.0000000
                but was
            14:30:45.0000000
            """, StringCompareShould.IgnoreLineEndings);
    }
}

#endif
