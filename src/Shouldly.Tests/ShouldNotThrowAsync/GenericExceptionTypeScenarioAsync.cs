namespace Shouldly.Tests.ShouldNotThrowAsync;

public class GenericExceptionTypeScenarioAsync
{
    [Fact]
    public async Task ShouldPassWhenNoExceptionIsThrown()
    {
        await Should.NotThrowAsync<InvalidOperationException>(() => Task.CompletedTask);

        var action = async () => await Task.Yield();
        await action.ShouldNotThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task OtherExceptionTypesPropagateToTheCaller()
    {
        var original = new ArgumentException("original");
        var action = async () =>
        {
            await Task.Yield();
            throw original;
        };

        (await Should.ThrowAsync<ArgumentException>(() => Should.NotThrowAsync<InvalidOperationException>(action)))
            .ShouldBeSameAs(original);

        (await Should.ThrowAsync<ArgumentException>(() => action.ShouldNotThrowAsync<InvalidOperationException>()))
            .ShouldBeSameAs(original);
    }

    [Fact]
    [UseCulture("en-US")]
    public async Task StaticMethodShouldFailWhenExceptionTypeIsThrown()
    {
        var action = () => Task.FromException(new InvalidOperationException());

        var exception = await Should.ThrowAsync<ShouldAssertException>(() =>
            Should.NotThrowAsync<InvalidOperationException>(action, "Some additional context"));

        exception.Message.ShouldMatchApproved(_ => _.NoDiff());
    }

    [Fact]
    [UseCulture("en-US")]
    public async Task ExtensionMethodShouldFailWhenExceptionTypeIsThrown()
    {
        var action = () => Task.FromException(new InvalidOperationException());

        var exception = await Should.ThrowAsync<ShouldAssertException>(() =>
            action.ShouldNotThrowAsync<InvalidOperationException>("Some additional context"));

        exception.Message.ShouldMatchApproved(_ => _.NoDiff());
    }

    [Fact]
    public async Task ShouldFailWhenDerivedExceptionTypeIsThrown()
    {
        var action = async () =>
        {
            await Task.Yield();
            throw new InvalidOperationException("the operation failed");
        };

        var exception = await Should.ThrowAsync<ShouldAssertException>(() =>
            Should.NotThrowAsync<SystemException>(action, "Some additional context"));

        exception.Message.ShouldMatchApproved(_ => _.NoDiff());
    }

    [Fact]
    public async Task DisallowedExceptionIsKeptAsTheInnerException()
    {
        var thrown = new InvalidOperationException("the operation failed");
        var action = () => Task.FromException(thrown);

        var exception = await Should.ThrowAsync<ShouldAssertException>(() =>
            action.ShouldNotThrowAsync<InvalidOperationException>());

        exception.InnerException.ShouldBeSameAs(thrown);
    }

    [Fact]
    public async Task SynchronousThrowOfTheDisallowedTypeShouldFail()
    {
        var action = () => ValidateThenRun(-1);

        var exception = await Should.ThrowAsync<ShouldAssertException>(() =>
            Should.NotThrowAsync<InvalidOperationException>(action, "Some additional context"));

        exception.Message.ShouldContainWithoutWhitespace(
            """
            `action` should not throw System.InvalidOperationException but did, with message "Value must not be negative."
            Additional Info: Some additional context
            """);
    }

    [Fact]
    public async Task SynchronousThrowOfAnotherTypePropagatesToTheCaller()
    {
        var action = () => ValidateThenRun(-1);

        await Should.ThrowAsync<InvalidOperationException>(() =>
            action.ShouldNotThrowAsync<ArgumentException>());
    }

    [Fact]
    public async Task CanceledTaskShouldFailWhenCancellationIsDisallowed()
    {
        var action = () => Task.FromCanceled(new CancellationToken(canceled: true));

        var exception = await Should.ThrowAsync<ShouldAssertException>(() =>
            action.ShouldNotThrowAsync<OperationCanceledException>());

        exception.Message.ShouldContainWithoutWhitespace(
            """
            `action` should not throw System.OperationCanceledException but threw System.Threading.Tasks.TaskCanceledException
            """);
    }

    [Fact]
    public async Task CanceledTaskPropagatesWhenCancellationIsNotDisallowed()
    {
        var action = () => Task.FromCanceled(new CancellationToken(canceled: true));

        await Should.ThrowAsync<TaskCanceledException>(() =>
            action.ShouldNotThrowAsync<InvalidOperationException>());
    }

    [Fact]
    public async Task ResultTypedOverloadIsStillChosenWhenTheResultIsAnException()
    {
        // NotThrowAsync<T>(Func<Task<T>>) predates NotThrowAsync<TException>(Func<Task>): when the
        // delegate returns a Task<T>, T is the result type, even if T is itself an exception type.
        var expected = new ArgumentException();

        ArgumentException fromLambda = await Should.NotThrowAsync<ArgumentException>(() => Task.FromResult(expected));
        fromLambda.ShouldBeSameAs(expected);

        Func<Task<ArgumentException>> action = () => Task.FromResult(expected);
        ArgumentException fromExtension = await action.ShouldNotThrowAsync<ArgumentException>();
        fromExtension.ShouldBeSameAs(expected);

        Exception fromMethodGroup = await Should.NotThrowAsync<Exception>(GetExceptionAsync);
        fromMethodGroup.ShouldBeOfType<Exception>();
    }

    [Fact]
    public async Task TaskOfTIsCheckedForTheDisallowedType()
    {
        var action = () => Task.FromException<int>(new InvalidOperationException());

        await Should.ThrowAsync<ShouldAssertException>(() =>
            action.ShouldNotThrowAsync<InvalidOperationException>());
        await Should.ThrowAsync<ShouldAssertException>(() =>
            Should.NotThrowAsync<InvalidOperationException>(() => Task.FromException<int>(new InvalidOperationException())));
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
