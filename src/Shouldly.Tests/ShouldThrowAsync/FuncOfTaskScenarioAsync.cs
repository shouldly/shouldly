#if NET8_0_OR_GREATER
using Microsoft.Extensions.Time.Testing;
#endif
using Xunit.Sdk;

namespace Shouldly.Tests.ShouldThrowAsync;

public class FuncOfTaskScenarioAsync
{
    [Fact]
    public async Task ShouldThrowAWobbly()
    {
        try
        {
            var action = () => Task.CompletedTask;

            await action.ShouldThrowAsync<InvalidOperationException>("Some additional context");
        }
        catch (ShouldAssertException ex)
        {
            ex.Message.ShouldContainWithoutWhitespace(
                """
                `action` should throw System.InvalidOperationException but did not
                Additional Info:
                Some additional context
                """);
        }
    }

#if NET8_0_OR_GREATER
    [Fact]
    public async Task ShouldThrowAWobbly_WhenATaskIsCancelled()
    {
        // Arrange.
        // Cancel this calling code after 5 seconds.
        var timeProvider = new FakeTimeProvider();
        var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(5), timeProvider);
        var task = Task.Delay(TimeSpan.FromSeconds(10), timeProvider, cancellationTokenSource.Token);

        // Act.
        var assertTask = Should.ThrowAsync<TaskCanceledException>(() => task);
        timeProvider.Advance(TimeSpan.FromSeconds(6));
        var result = await assertTask;

        // Assert.
        result.ShouldNotBeNull();
    }
#endif

    [Fact]
    public async Task ShouldThrowAWobbly_ExceptionTypePassedIn()
    {
        try
        {
            var action = () => Task.CompletedTask;

            await action.ShouldThrowAsync(typeof(InvalidOperationException), "Some additional context");
        }
        catch (ShouldAssertException ex)
        {
            ex.Message.ShouldContainWithoutWhitespace(
                """
                `action` should throw System.InvalidOperationException but did not
                Additional Info:
                Some additional context
                """);
        }
    }

    [Fact]
    public async Task ShouldPass()
    {
        var action = () => Task.FromException(new InvalidOperationException());

        await action.ShouldThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task ShouldPass_ExceptionTypePassedIn()
    {
        var action = () => Task.FromException(new InvalidOperationException());

        await action.ShouldThrowAsync(typeof(InvalidOperationException));
    }

    [Fact]
    public async Task ShouldThrowAsync()
    {
        try
        {
            #region ShouldThrowAsync

            Task doSomething() => Task.CompletedTask;
            var exception = await Should.ThrowAsync<DivideByZeroException>(() => doSomething());
            #endregion
        }
        catch (Exception e)
        {
            var ex = e.ShouldBeOfType<ShouldAssertException>();
            ex.Message.ShouldMatchApproved();
        }
    }

    [Fact] // Issue 554
    public async Task ShouldThrowAssertException()
    {
        try
        {
            Task doSomething() => throw new DivideByZeroException();
            await Should.ThrowAsync<TimeoutException>(() => doSomething());
        }
        catch (Exception e)
        {
            var ex = e.ShouldBeOfType<ShouldAssertException>();
            ex.Message.ShouldContainWithoutWhitespace(
                """
                Task `doSomething()`
                should throw
                System.TimeoutException
                but threw
                System.DivideByZeroException
                """);
        }
    }

    [Fact] // Issue 554
    public async Task AsyncShouldThrowAssertException()
    {
        try
        {
            Func<Task> doSomething = () => throw new DivideByZeroException();
            await Should.ThrowAsync<TimeoutException>(async () => await doSomething());
        }
        catch (Exception e)
        {
            var ex = e.ShouldBeOfType<ShouldAssertException>();
            ex.Message.ShouldContainWithoutWhitespace(
                """
                Task `async () => await doSomething()`
                should throw
                System.TimeoutException
                but threw
                System.DivideByZeroException
                """);
        }
    }

    [Fact] // Issue 818
    public async Task ShouldThrowAssertException_ExceptionTypeIsException()
    {
        try
        {
            var doSomething = () => Task.CompletedTask;
            await Should.ThrowAsync<Exception>(async () => await doSomething());
        }
        catch (Exception e)
        {
            var ex = e.ShouldBeOfType<ShouldAssertException>();
            ex.Message.ShouldContainWithoutWhitespace(
                """
                Task `async () => await doSomething()`
                should throw
                System.Exception
                but did not
                """);
            return;
        }

        throw new XunitException("ShouldThrowAsync did not throw");
    }

    [Fact]
    public async Task ShouldPassWhenCanceledTaskThrowsDerivedException_ExceptionTypePassedIn()
    {
        var expected = new OperationCanceledException();

        async Task ThrowAsync()
        {
            await Task.Yield();
            throw expected;
        }

        var ex = await Should.ThrowAsync(ThrowAsync, typeof(Exception));

        ex.ShouldBeSameAs(expected);
    }

    [Fact]
    public async Task ShouldFailWhenExceptionIsNotAssignable_ExceptionTypePassedIn()
    {
        var action = () => Task.FromException(new InvalidOperationException("db down"));

        try
        {
            await action.ShouldThrowAsync(typeof(ArgumentException));
        }
        catch (ShouldAssertException ex)
        {
            ex.Message.ShouldBe(
                """
                Task `action`
                    should throw
                System.ArgumentException
                    but threw
                System.InvalidOperationException
                    with message
                "db down"
                """, StringCompareShould.IgnoreLineEndings);
            return;
        }

        throw new XunitException("ShouldThrowAsync did not throw");
    }
}