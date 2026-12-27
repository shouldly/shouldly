namespace Shouldly.Tests.ShouldThrowExactly;

public class FuncOfTaskScenario
{
    [Fact]
    public void ShouldPassWhenExactTypeIsThrown()
    {
        var expected = new ArgumentException();
        var action = () => Task.FromException(expected);

        var ex = action.ShouldThrowExactly<ArgumentException>();

        ex.ShouldBeSameAs(expected);
    }

    [Fact]
    public void ShouldPassWhenExactTypeIsThrown_Static()
    {
        var expected = new ArgumentException();

        var ex = Should.ThrowExactly<ArgumentException>(() => Task.FromException(expected));

        ex.ShouldBeSameAs(expected);
    }

    [Fact]
    public void ShouldPassWhenExactTypeIsThrownWithinTimeout()
    {
        var expected = new ArgumentException();
        var action = () => Task.FromException(expected);

        action.ShouldThrowExactly<ArgumentException>(TimeSpan.FromSeconds(10)).ShouldBeSameAs(expected);
        Should.ThrowExactly<ArgumentException>(action, TimeSpan.FromSeconds(10)).ShouldBeSameAs(expected);
    }

    [Fact]
    [UseCulture("en-US")]
    public void DerivedExceptionShouldFail()
    {
        var action = () => Task.FromException(new ArgumentNullException());
        Verify.ShouldFail(() =>
            action.ShouldThrowExactly<ArgumentException>("Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void DerivedExceptionShouldFailWithinTimeout()
    {
        var action = () => Task.FromException(new ArgumentNullException());
        Verify.ShouldFail(() =>
            action.ShouldThrowExactly<ArgumentException>(TimeSpan.FromSeconds(10), "Some additional context"));
    }

    [Fact]
    public void NotThrowingShouldFail()
    {
        var action = () => Task.CompletedTask;
        Verify.ShouldFail(() =>
            action.ShouldThrowExactly<InvalidOperationException>("Some additional context"));
    }

    [Fact]
    public void TimeoutShouldNotBeReportedAsWrongException()
    {
        var tcs = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        Func<Task> perpetual = () => tcs.Task;

        Should.Throw<ShouldCompleteInException>(
            () => perpetual.ShouldThrowExactly<InvalidOperationException>(TimeSpan.FromSeconds(0.1)));
    }

    [Fact]
    public void AggregateExceptionThrownSynchronouslyShouldNotBeUnwrapped()
    {
        var expected = new AggregateException(new ArgumentException());
        Func<Task> action = () => throw expected;

        action.ShouldThrowExactly<AggregateException>().ShouldBeSameAs(expected);
        Should.Throw<ShouldAssertException>(() => action.ShouldThrowExactly<ArgumentException>());
    }

    [Fact]
    public void AggregateExceptionFaultingTheTaskShouldNotBeUnwrapped()
    {
        var expected = new AggregateException(new ArgumentException());
        var action = () => Task.FromException(expected);

        action.ShouldThrowExactly<AggregateException>().ShouldBeSameAs(expected);
        Should.Throw<ShouldAssertException>(() => action.ShouldThrowExactly<ArgumentException>());
    }
}