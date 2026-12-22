namespace Shouldly.Tests.ShouldThrowExactly;

public class FuncOfTaskScenarioAsync
{
    [Fact]
    public async Task ShouldPassWhenExactTypeIsThrown()
    {
        var expected = new ArgumentException();
        var action = async () =>
        {
            await Task.Yield();
            throw expected;
        };

        var ex = await action.ShouldThrowExactlyAsync<ArgumentException>();

        ex.ShouldBeSameAs(expected);
    }

    [Fact]
    public async Task ShouldPassWhenExactTypeIsThrown_Static()
    {
        var expected = new ArgumentException();

        var ex = await Should.ThrowExactlyAsync<ArgumentException>(() => Task.FromException<string>(expected));

        ex.ShouldBeSameAs(expected);
    }

    [Fact]
    [UseCulture("en-US")]
    public async Task DerivedExceptionShouldFail()
    {
        var action = () => Task.FromException(new ArgumentNullException());

        var ex = await Should.ThrowAsync<ShouldAssertException>(() =>
            action.ShouldThrowExactlyAsync<ArgumentException>("Some additional context"));

        ex.Message.ShouldMatchApproved(c => c.NoDiff());
    }

    [Fact]
    public async Task ShouldThrowExactlyAsync()
    {
        #region ShouldThrowExactlyAsync

        Task<int> registerAsync(string name) => Task.FromException<int>(new ArgumentNullException(nameof(name)));
        var exception = await Should.ThrowExactlyAsync<ArgumentNullException>(() => registerAsync(null!));
        exception.ParamName.ShouldBe("name");
        #endregion
    }

    [Fact]
    [UseCulture("en-US")]
    public async Task DerivedExceptionShouldFail_Static()
    {
        Task DoSomething() => Task.FromException(new ArgumentNullException());

        var ex = await Should.ThrowAsync<ShouldAssertException>(() =>
            Should.ThrowExactlyAsync<ArgumentException>(() => DoSomething()));

        ex.Message.ShouldMatchApproved(c => c.NoDiff());
    }

    [Fact]
    public async Task NotThrowingShouldFail()
    {
        var action = () => Task.CompletedTask;

        var ex = await Should.ThrowAsync<ShouldAssertException>(() =>
            action.ShouldThrowExactlyAsync<InvalidOperationException>("Some additional context"));

        ex.Message.ShouldMatchApproved(c => c.NoDiff());
    }

    [Fact]
    public async Task AggregateExceptionFaultingTheTaskShouldNotBeUnwrapped()
    {
        var expected = new AggregateException(new ArgumentException());
        var action = () => Task.FromException(expected);

        (await action.ShouldThrowExactlyAsync<AggregateException>()).ShouldBeSameAs(expected);
        await Should.ThrowAsync<ShouldAssertException>(() => action.ShouldThrowExactlyAsync<ArgumentException>());
    }
}