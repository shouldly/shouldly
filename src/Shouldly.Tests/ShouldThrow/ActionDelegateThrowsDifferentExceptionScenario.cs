namespace Shouldly.Tests.ShouldThrow;

public class ActionDelegateThrowsDifferentExceptionScenario
{
    [Fact]
    [UseCulture("en-US")]
    public void NestedBlockLambdaWithoutAdditionalInformationsScenarioShouldFail()
    {
        Action action = () => throw new RankException();
        Verify.ShouldFail(() =>
            action.ShouldThrow<InvalidOperationException>("Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void NestedBlockLambdaWithoutAdditionalInformationsScenarioShouldFail_ExceptionTypePassedIn()
    {
        Action action = () => throw new RankException();
        Verify.ShouldFail(() =>
            action.ShouldThrow(typeof(InvalidOperationException), "Some additional context"));
    }

    [Fact]
    public void MultiLineMessageShouldBeShownWhole()
    {
        Action action = () => throw new RankException("first {0} line\nsecond line");
        Verify.ShouldFail(() =>
            action.ShouldThrow<InvalidOperationException>("Some additional context"));
    }

    [Fact]
    public void EmptyMessageShouldBeShownAsEmpty()
    {
        Action action = () => throw new RankException("");
        Verify.ShouldFail(() =>
            action.ShouldThrow<InvalidOperationException>("Some additional context"));
    }
}