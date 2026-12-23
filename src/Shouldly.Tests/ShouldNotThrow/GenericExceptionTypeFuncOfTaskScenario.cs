using static Shouldly.Tests.CommonWaitDurations;

namespace Shouldly.Tests.ShouldNotThrow;

public class GenericExceptionTypeFuncOfTaskScenario
{
    static bool shouldThrow = true;

    [Fact]
    public void ShouldPassWhenNoExceptionIsThrown()
    {
        Should.NotThrow<InvalidOperationException>(() => Task.CompletedTask);
        Should.NotThrow<InvalidOperationException>(() => Task.CompletedTask, LongWait);

        // Needs a free thread pool thread, which can take seconds to get while other tests are blocking them
        var action = async () => await Task.Yield();
        action.ShouldNotThrow<InvalidOperationException>();
        action.ShouldNotThrow<InvalidOperationException>(LongWait);
    }

    [Fact]
    public void OtherExceptionTypesPropagateToTheCaller()
    {
        var original = new ArgumentException("original");
        var action = () => ThrowAsync(original);

        var fromStatic = Should.Throw<ArgumentException>(() => Should.NotThrow<InvalidOperationException>(action));
        fromStatic.ShouldBeSameAs(original);
        fromStatic.StackTrace.ShouldNotBeNull().ShouldContain(nameof(ThrowAsync));

        Should.Throw<ArgumentException>(() => action.ShouldNotThrow<InvalidOperationException>())
            .ShouldBeSameAs(original);
    }

    [Fact]
    [UseCulture("en-US")]
    public void StaticMethodShouldFailWhenExceptionTypeIsThrown()
    {
        var action = () => Task.FromException(new InvalidOperationException());
        Verify.ShouldFail(() =>
            Should.NotThrow<InvalidOperationException>(action, "Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void ExtensionMethodShouldFailWhenExceptionTypeIsThrown()
    {
        var action = () => Task.FromException(new InvalidOperationException());
        Verify.ShouldFail(() =>
            action.ShouldNotThrow<InvalidOperationException>("Some additional context"));
    }

    [Fact]
    public void ShouldFailWhenDerivedExceptionTypeIsThrown()
    {
        var action = () => ThrowAsync(new InvalidOperationException("the operation failed"));
        Verify.ShouldFail(() =>
            Should.NotThrow<SystemException>(action, "Some additional context"));
    }

    [Fact]
    public void DisallowedExceptionIsKeptAsTheInnerException()
    {
        var thrown = new InvalidOperationException("the operation failed");
        var action = () => Task.FromException(thrown);

        var exception = Should.Throw<ShouldAssertException>(() =>
            action.ShouldNotThrow<InvalidOperationException>());

        exception.InnerException.ShouldBeSameAs(thrown);
    }

    // Before NotThrow<TException>(Func<Task>) existed, the lambdas below bound to
    // NotThrow<TException>(Action): the returned task was discarded and never checked,
    // and an async lambda became async void.
    [Fact]
    public void TaskReturnedByALambdaIsWaitedOn()
    {
        Should.Throw<ShouldAssertException>(() =>
            Should.NotThrow<InvalidOperationException>(() => Task.FromException(new InvalidOperationException())));
    }

    [Fact]
    public void AsyncLambdaIsWaitedOn()
    {
        var exception = Should.Throw<ShouldAssertException>(() =>
            Should.NotThrow<InvalidOperationException>(async () =>
            {
                await Task.Yield();
                if (shouldThrow)
                    throw new InvalidOperationException("the operation failed");
            }));

        exception.InnerException.ShouldBeOfType<InvalidOperationException>();
    }

    // An async lambda that always throws used to bind to NotThrow<T>(Func<Task<T>>), with
    // TException taken as the result type, so every exception type failed the assertion.
    [Fact]
    public void AlwaysThrowingAsyncLambdaPropagatesOtherExceptionTypes()
    {
        Should.Throw<ArgumentException>(() =>
            Should.NotThrow<InvalidOperationException>(async () =>
            {
                await Task.Yield();
                throw new ArgumentException();
            }));
    }

    [Fact]
    public void SynchronousThrowOfTheDisallowedTypeShouldFail()
    {
        var action = () => ValidateThenRun(-1);

        var exception = Should.Throw<ShouldAssertException>(() =>
            Should.NotThrow<InvalidOperationException>(action, "Some additional context"));

        exception.Message.ShouldContainWithoutWhitespace(
            """
            `action` should not throw System.InvalidOperationException but did, with message "Value must not be negative."
            Additional Info: Some additional context
            """);
    }

    [Fact]
    public void SynchronousThrowOfAnotherTypePropagatesToTheCaller()
    {
        var action = () => ValidateThenRun(-1);

        Should.Throw<InvalidOperationException>(() =>
            action.ShouldNotThrow<ArgumentException>());
    }

    [Fact]
    public void CanceledTaskShouldFailWhenCancellationIsDisallowed()
    {
        var action = () => Task.FromCanceled(new CancellationToken(canceled: true));

        var exception = Should.Throw<ShouldAssertException>(() =>
            Should.NotThrow<OperationCanceledException>(action));

        exception.Message.ShouldContainWithoutWhitespace(
            """
            `action` should not throw System.OperationCanceledException but threw System.Threading.Tasks.TaskCanceledException
            """);
    }

    [Fact]
    public void CanceledTaskPropagatesWhenCancellationIsNotDisallowed()
    {
        var action = () => Task.FromCanceled(new CancellationToken(canceled: true));

        Should.Throw<TaskCanceledException>(() =>
            action.ShouldNotThrow<InvalidOperationException>());
    }

    [Fact]
    public void TimeoutIsReportedEvenWhenTimeoutExceptionIsDisallowed()
    {
        var taskCompletionSource = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        Func<Task> perpetual = () => taskCompletionSource.Task;

        Should.Throw<ShouldCompleteInException>(() =>
            perpetual.ShouldNotThrow<TimeoutException>(TimeSpan.FromSeconds(0.5)));
        Should.Throw<ShouldCompleteInException>(() =>
            Should.NotThrow<TimeoutException>(perpetual, TimeSpan.FromSeconds(0.5)));
    }

    [Fact]
    public void TaskOfTIsCheckedForTheDisallowedType()
    {
        var action = () => Task.FromException<int>(new InvalidOperationException());

        Should.Throw<ShouldAssertException>(() =>
            action.ShouldNotThrow<InvalidOperationException>());
        Should.Throw<ShouldAssertException>(() =>
            Should.NotThrow<InvalidOperationException>(() => Task.FromException<int>(new InvalidOperationException())));
    }

    [Fact]
    public void ResultTypedOverloadIsStillChosenWhenTheResultIsAnException()
    {
        // NotThrow<T>(Func<Task<T>>) predates NotThrow<TException>(Func<Task>): when the
        // delegate returns a Task<T>, T is the result type, even if T is itself an exception type.
        var expected = new ArgumentException();

        ArgumentException fromLambda = Should.NotThrow<ArgumentException>(() => Task.FromResult(expected));
        fromLambda.ShouldBeSameAs(expected);

        Func<Task<ArgumentException>> action = () => Task.FromResult(expected);
        ArgumentException fromExtension = action.ShouldNotThrow<ArgumentException>();
        fromExtension.ShouldBeSameAs(expected);

        Exception fromMethodGroup = Should.NotThrow<Exception>(GetExceptionAsync);
        fromMethodGroup.ShouldBeOfType<Exception>();
    }

    private static async Task ThrowAsync(Exception exception)
    {
        await Task.Yield();
        throw exception;
    }

    // Deliberately not async: the exception is thrown before any task is returned.
    private static Task ValidateThenRun(int value)
    {
        if (value < 0)
            throw new InvalidOperationException("Value must not be negative.");

        return Task.CompletedTask;
    }

    private static Task<Exception> GetExceptionAsync() => Task.FromResult(new Exception());
}
