namespace Shouldly.Tests.ShouldBe.WithTolerance;

public class InvalidToleranceScenarios
{
    public static TheoryData<double> InvalidDoubleTolerances() =>
    [
        -0.01,
        double.NegativeInfinity,
        double.NaN
    ];

    [Theory]
    [MemberData(nameof(InvalidDoubleTolerances))]
    public void FloatingPointOverloadsRejectNegativeAndNaNTolerance(double tolerance)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => 1.0.ShouldBe(1.0, tolerance))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => 1.0f.ShouldBe(1.0f, tolerance))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => new[] { 1.0 }.ShouldBe([1.0], tolerance))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => new[] { 1.0f }.ShouldBe([1.0f], tolerance))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => new[] { 1.0 }.ShouldContain(1.0, tolerance))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => new[] { 1.0f }.ShouldContain(1.0f, tolerance))
            .ParamName.ShouldBe("tolerance");
    }

    [Fact]
    public void DecimalOverloadsRejectNegativeTolerance()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => 1m.ShouldBe(1m, -0.01m))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => new[] { 1m }.ShouldBe([1m], -0.01m))
            .ParamName.ShouldBe("tolerance");
    }

    [Fact]
    public void DateTimeAndTimeSpanOverloadsRejectNegativeTolerance()
    {
        var negative = TimeSpan.FromTicks(-1);
        var dateTime = new DateTime(2000, 6, 1);
        var dateTimeOffset = new DateTimeOffset(dateTime, TimeSpan.Zero);
        var timeSpan = TimeSpan.FromSeconds(1);

        Should.Throw<ArgumentOutOfRangeException>(() => dateTime.ShouldBe(dateTime, negative))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => dateTime.ShouldNotBe(dateTime, negative))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => dateTimeOffset.ShouldBe(dateTimeOffset, negative))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => dateTimeOffset.ShouldNotBe(dateTimeOffset, negative))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => timeSpan.ShouldBe(timeSpan, negative))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => timeSpan.ShouldNotBe(timeSpan, negative))
            .ParamName.ShouldBe("tolerance");
        Should.Throw<ArgumentOutOfRangeException>(() => timeSpan.ShouldBe(timeSpan, TimeSpan.MinValue))
            .ParamName.ShouldBe("tolerance");
    }

    [Fact]
    public void ZeroAndPositiveInfinityTolerancesAreAccepted()
    {
        1.0.ShouldBe(1.0, 0.0);
        1.0.ShouldBe(1.0, -0.0);
        1.0.ShouldBe(100.0, double.PositiveInfinity);
        1.0f.ShouldBe(1.0f, 0.0);
        1m.ShouldBe(1m, 0m);
        new[] { 1.0 }.ShouldContain(1.0, 0.0);
        new[] { 1.0f }.ShouldContain(1.0f, 0.0);
        TimeSpan.FromSeconds(1).ShouldBe(TimeSpan.FromSeconds(1), TimeSpan.Zero);
    }
}
