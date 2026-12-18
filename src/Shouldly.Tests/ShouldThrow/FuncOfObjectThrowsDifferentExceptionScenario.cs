namespace Shouldly.Tests.ShouldThrow;

public class FuncOfObjectThrowsDifferentExceptionScenario
{
    [Fact]
    [UseCulture("en-US")]
    public void NestedBlockLambdaWithoutAdditionalInformationsScenarioShouldFail()
    {
        Func<object> action = () => throw new RankException();
        Verify.ShouldFail(() =>
            action.ShouldThrow<InvalidOperationException>("Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void NestedBlockLambdaWithoutAdditionalInformationsScenarioShouldFail_ExceptionTypePassedIn()
    {
        Func<object> action = () => throw new RankException();
        Verify.ShouldFail(() =>
            action.ShouldThrow(typeof(InvalidOperationException), "Some additional context"));
    }
}