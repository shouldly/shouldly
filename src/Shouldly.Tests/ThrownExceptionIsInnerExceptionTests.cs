namespace Shouldly.Tests;

public class ThrownExceptionIsInnerExceptionTests
{
    private readonly InvalidOperationException _thrown = new("db down");
    private readonly Action _action;
    private readonly Func<object?> _func;
    private readonly Func<Task> _funcOfTask;
    private readonly Func<Task<string>> _funcOfTaskOfString;

    public ThrownExceptionIsInnerExceptionTests()
    {
        _action = () => throw _thrown;
        _func = () => throw _thrown;
        _funcOfTask = () => Task.FromException(_thrown);
        _funcOfTaskOfString = () => Task.FromException<string>(_thrown);
    }

    [Fact]
    public void ThrowAction() =>
        ShouldKeepThrown(() => _action.ShouldThrow<ArgumentException>());

    [Fact]
    public void ThrowActionWithType() =>
        ShouldKeepThrown(() => _action.ShouldThrow(typeof(ArgumentException)));

    [Fact]
    public void ThrowExactlyAction() =>
        ShouldKeepThrown(() => _action.ShouldThrowExactly<ArgumentException>());

    [Fact]
    public void ThrowFunc() =>
        ShouldKeepThrown(() => _func.ShouldThrow<ArgumentException>());

    [Fact]
    public void ThrowFuncWithType() =>
        ShouldKeepThrown(() => _func.ShouldThrow(typeof(ArgumentException)));

    [Fact]
    public void ThrowFuncOfTask() =>
        ShouldKeepThrown(() => _funcOfTask.ShouldThrow<ArgumentException>());

    [Fact]
    public void ThrowFuncOfTaskWithType() =>
        ShouldKeepThrown(() => _funcOfTask.ShouldThrow(typeof(ArgumentException)));

    [Fact]
    public void ThrowExactlyFuncOfTask() =>
        ShouldKeepThrown(() => _funcOfTask.ShouldThrowExactly<ArgumentException>());

    [Fact]
    public Task ThrowAsync() =>
        ShouldKeepThrownAsync(() => _funcOfTask.ShouldThrowAsync<ArgumentException>());

    [Fact]
    public Task ThrowAsyncWithType() =>
        ShouldKeepThrownAsync(() => _funcOfTask.ShouldThrowAsync(typeof(ArgumentException)));

    [Fact]
    public Task ThrowExactlyAsync() =>
        ShouldKeepThrownAsync(() => _funcOfTask.ShouldThrowExactlyAsync<ArgumentException>());

    [Fact]
    public void NotThrowAction() =>
        ShouldKeepThrown(() => _action.ShouldNotThrow());

    [Fact]
    public void NotThrowFunc() =>
        ShouldKeepThrown(() => _func.ShouldNotThrow());

    [Fact]
    public void NotThrowFuncOfTask() =>
        ShouldKeepThrown(() => _funcOfTask.ShouldNotThrow());

    [Fact]
    public void NotThrowFuncOfTaskOfString() =>
        ShouldKeepThrown(() => _funcOfTaskOfString.ShouldNotThrow());

    [Fact]
    public Task NotThrowAsync() =>
        ShouldKeepThrownAsync(() => _funcOfTask.ShouldNotThrowAsync());

    [Fact]
    public Task NotThrowAsyncOfString() =>
        ShouldKeepThrownAsync(() => _funcOfTaskOfString.ShouldNotThrowAsync());

    [Fact]
    public Task NotThrowAsyncWhenThrownBeforeATaskIsReturned() =>
        ShouldKeepThrownAsync(() => Should.NotThrowAsync(Task () => throw _thrown));

    [Fact]
    public async Task EveryExceptionOfATaskWithSeveralIsKept()
    {
        var alsoThrown = new RankException();
        var action = () => Task.WhenAll(Task.FromException(_thrown), Task.FromException(alsoThrown));

        ShouldKeepBoth(Should.Throw<ShouldAssertException>(() => action.ShouldNotThrow()));
        ShouldKeepBoth(await Should.ThrowAsync<ShouldAssertException>(() => action.ShouldNotThrowAsync()));

        void ShouldKeepBoth(ShouldAssertException failure) =>
            failure.InnerException.ShouldBeOfType<AggregateException>()
                .Flatten().InnerExceptions.ShouldBe([_thrown, alsoThrown]);
    }

    [Fact]
    public async Task AnAggregateExceptionThrownByTheCodeIsKept()
    {
        var aggregate = new AggregateException(_thrown);

        Should.Throw<ShouldAssertException>(() => Should.NotThrow(Task () => throw aggregate))
            .InnerException.ShouldBeSameAs(aggregate);
        (await Should.ThrowAsync<ShouldAssertException>(() => Should.NotThrowAsync(() => Task.FromException(aggregate))))
            .InnerException.ShouldBeSameAs(aggregate);
    }

    [Fact]
    public void AnAggregateExceptionATaskFailedWithIsKept()
    {
        var aggregate = new AggregateException(_thrown);
        Func<Task> funcOfTask = () => Task.FromException(aggregate);
        Func<Task<string>> funcOfTaskOfString = () => Task.FromException<string>(aggregate);

        Should.Throw<ShouldAssertException>(() => funcOfTask.ShouldNotThrow())
            .InnerException.ShouldBeSameAs(aggregate);
        Should.Throw<ShouldAssertException>(() => funcOfTaskOfString.ShouldNotThrow())
            .InnerException.ShouldBeSameAs(aggregate);
    }

    private void ShouldKeepThrown(Action failing) =>
        Should.Throw<ShouldAssertException>(failing).InnerException.ShouldBeSameAs(_thrown);

    private async Task ShouldKeepThrownAsync(Func<Task> failing) =>
        (await Should.ThrowAsync<ShouldAssertException>(failing)).InnerException.ShouldBeSameAs(_thrown);
}
