namespace Shouldly.Tests.ShouldNotThrow;

public class FuncOfTaskScenario
{
    [Fact]
    [UseCulture("en-US")]
    public void FuncOfTaskScenarioShouldFail()
    {
        var action = () => Task.Run(() => throw new RankException(), TestContext.Current.CancellationToken);

        Verify.ShouldFail(() =>
            action.ShouldNotThrow("Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        var action = () => Task.Run(() => { }, TestContext.Current.CancellationToken);

        action.ShouldNotThrow();
    }
}
