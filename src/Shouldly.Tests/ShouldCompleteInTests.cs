using static Shouldly.Tests.CommonWaitDurations;

namespace Shouldly.Tests;

public class ShouldCompleteInTests
{
    [Fact]
    public void ShouldCompleteIn_WhenFinishBeforeTimeout()
    {
        Should.NotThrow(
            () => Should.CompleteIn(
                () => Thread.Sleep(ShortWait),
                LongWait));
    }

    [Fact]
    public void ShouldCompleteIn_WhenFinishAfterTimeout()
    {
        var ex = Should.Throw<ShouldlyTimeoutException>(
            () => Should.CompleteIn(
                () => Thread.Sleep(LongWait),
                ShortWait,
                "Some additional context"));

      ex.Message.ShouldContainWithoutWhitespace(
            $"""
            Delegate
                should complete in
            {ShortWait}
                but did not
            Additional Info:
            Some additional context
            """);
    }

    [Fact]
    public void ShouldCompleteInTask_WhenFinishAfterTimeout()
    {
        var ex = Should.Throw<ShouldlyTimeoutException>(() =>
            Should.CompleteIn(
                () => Task.Run(
                    () => Thread.Sleep(LongWait)),
                ShortWait,
                "Some additional context"));

        ex.Message.ShouldContainWithoutWhitespace(
            $"""
            Task
                should complete in
            {ShortWait}
                but did not
            Additional Info:
            Some additional context
            """);
    }

    [Fact]
    public void ShouldCompleteIn_WhenThrowsNonTimeoutException()
    {
        Should.Throw<NotImplementedException>(
            () => Should.CompleteIn(
                () => throw new NotImplementedException(),
                LongWait));
    }

    [Fact]
    public void ShouldCompleteInT_WhenFinishBeforeTimeout()
    {
        Should.NotThrow(
            () => Should.CompleteIn(
            () =>
            {
                Thread.Sleep(ShortWait);
                return "";
            },
            LongWait));
    }

    [Fact]
    public void ShouldCompleteInT_WhenFinishAfterTimeout()
    {
        var ex = Should.Throw<ShouldlyTimeoutException>(
            () => Should.CompleteIn(
                () =>
                {
                    Thread.Sleep(LongWait);
                    return "";
                },
                ShortWait,
                "Some additional context"));

        ex.Message.ShouldContainWithoutWhitespace(
            $"""
            Delegate
                should complete in
            {ShortWait}
                but did not
            Additional Info:
            Some additional context
            """);
    }

    [Fact]
    public void ShouldCompleteInTaskT_WhenFinishAfterTimeout()
    {
        var ex = Should.Throw<ShouldlyTimeoutException>(
            () => Should.CompleteIn(() =>
                {
                    return Task.Run(
                        () =>
                        {
                            Thread.Sleep(LongWait);
                            return "";
                        });
                },
                ShortWait,
                "Some additional context"));

        ex.Message.ShouldContainWithoutWhitespace(
            $"""
            Task
                should complete in
            {ShortWait}
                but did not
            Additional Info:
            Some additional context
            """);
    }

    [Fact]
    public void ShouldCompleteInT_WhenThrowsNonTimeoutException()
    {
        Should.Throw<NotImplementedException>(
            () => Should.CompleteIn(
                new Func<string>(
                    () => throw new NotImplementedException()),
                LongWait));
    }

    // https://github.com/shouldly/shouldly/issues/867
    [Fact]
    public void ShouldCompleteInTask_OnSingleThreadedSynchronizationContext()
    {
        SingleThreadedSynchronizationContext.Run(() =>
        {
            var context = SynchronizationContext.Current;
            var completed = false;

            Should.CompleteIn(
                async () =>
                {
                    await Task.Yield();
                    completed = true;
                },
                LongWait);

            completed.ShouldBeTrue();
            SynchronizationContext.Current.ShouldBeSameAs(context);
        });
    }

    [Fact]
    public void ShouldCompleteInTaskT_OnSingleThreadedSynchronizationContext()
    {
        SingleThreadedSynchronizationContext.Run(() =>
        {
            var context = SynchronizationContext.Current;

            var result = Should.CompleteIn(
                async () =>
                {
                    await Task.Yield();
                    return "result";
                },
                LongWait);

            result.ShouldBe("result");
            SynchronizationContext.Current.ShouldBeSameAs(context);
        });
    }

    [Fact]
    public void ShouldCompleteInTask_RestoresSynchronizationContextOnFailure()
    {
        SingleThreadedSynchronizationContext.Run(() =>
        {
            var context = SynchronizationContext.Current;
            var neverCompletes = new TaskCompletionSource<string>();

            Should.Throw<ShouldCompleteInException>(
                () => Should.CompleteIn(new Func<Task>(() => neverCompletes.Task), ShortWait));
            SynchronizationContext.Current.ShouldBeSameAs(context);

            Should.Throw<NotImplementedException>(
                () => Should.CompleteIn(new Func<Task>(() => throw new NotImplementedException()), LongWait));
            SynchronizationContext.Current.ShouldBeSameAs(context);
        });
    }

    [Fact]
    public void ShouldCompleteInTaskT_RestoresSynchronizationContextOnFailure()
    {
        SingleThreadedSynchronizationContext.Run(() =>
        {
            var context = SynchronizationContext.Current;
            var neverCompletes = new TaskCompletionSource<string>();

            Should.Throw<ShouldCompleteInException>(
                () => Should.CompleteIn(new Func<Task<string>>(() => neverCompletes.Task), ShortWait));
            SynchronizationContext.Current.ShouldBeSameAs(context);

            Should.Throw<NotImplementedException>(
                () => Should.CompleteIn(new Func<Task<string>>(() => throw new NotImplementedException()), LongWait));
            SynchronizationContext.Current.ShouldBeSameAs(context);
        });
    }
}