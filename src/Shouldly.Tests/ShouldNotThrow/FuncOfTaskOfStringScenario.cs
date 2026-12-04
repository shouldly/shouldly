namespace Shouldly.Tests.ShouldNotThrow;

public class FuncOfTaskOfStringScenario
{
    [Fact]
    [UseCulture("en-US")]
    public void FuncOfTaskOfStringScenarioShouldFail()
    {
        var action = () => Task.FromException<string>(new RankException());

        Verify.ShouldFail(() =>
            action.ShouldNotThrow("Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        var action = () => Task.Run(() => "Foo");

        var result = action.ShouldNotThrow();
        result.ShouldBe("Foo");
    }
}
