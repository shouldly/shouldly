namespace Shouldly.Tests.ShouldBe.WithTolerance;

public class EnumerableIgnoreOrderScenario
{
    [Fact]
    public void DoublesWithinToleranceIgnoringOrderShouldPass()
    {
        // 1.0 matches both 1.009 and 0.991, while 1.018 matches only 1.009: exercises bipartite matching.
        new[] { 1.0, 1.018 }.ShouldBe([1.009, 0.991], 0.01, ignoreOrder: true);
        new[] { 3.14, 1.0 }.ShouldBe([1.005, 3.145], 0.01, ignoreOrder: true);
    }

    [Fact]
    public void FloatsWithinToleranceIgnoringOrderShouldPass()
    {
        new[] { 3.14f, 1.0f }.ShouldBe([1.005f, 3.145f], 0.01, ignoreOrder: true);
    }

    [Fact]
    public void DecimalsWithinToleranceIgnoringOrderShouldPass()
    {
        new[] { 3.14m, 1.0m }.ShouldBe([1.005m, 3.145m], 0.01m, ignoreOrder: true);
    }

    [Fact]
    [UseCulture("en-US")]
    public void DoublesWithinToleranceIgnoringOrderShouldFail()
    {
        var readings = new[] { 2.005, 1.0, 3.5 };
        Verify.ShouldFail(() =>
            readings.ShouldBe([1.0, 2.0, 3.0], 0.01, ignoreOrder: true, "Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void FloatsWithinToleranceIgnoringOrderShouldFail()
    {
        var readings = new[] { 2.005f, 1.0f, 3.5f };
        Verify.ShouldFail(() =>
            readings.ShouldBe([1.0f, 2.0f, 3.0f], 0.01, ignoreOrder: true, "Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void DecimalsWithinToleranceIgnoringOrderShouldFail()
    {
        var readings = new[] { 2.005m, 1.0m, 3.5m };
        Verify.ShouldFail(() =>
            readings.ShouldBe([1.0m, 2.0m, 3.0m], 0.01m, ignoreOrder: true, "Some additional context"));
    }
}
