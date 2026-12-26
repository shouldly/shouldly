namespace Shouldly.Analyzers.Tests;

using Verify = Verify<NeverRunsAnalyzer>;

public class NeverRunsTests
{
    [Theory]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.SaveFastAsync());")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.CountAsync());")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => { return service.SaveFastAsync(); });")]
    [InlineData("{|SHLDLY1004:Should.NotThrow<ArgumentException>|}(() => service.SaveFastAsync());")]
    [InlineData("Func<ValueTask> save = () => service.SaveFastAsync(); {|SHLDLY1004:save.ShouldNotThrow|}();")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.SaveAsync().ConfigureAwait(false));")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.CountAsync().ConfigureAwait(false));")]
    [InlineData("{|SHLDLY1004:Should.CompleteIn|}(() => service.SaveAsync().ConfigureAwait(false), TimeSpan.FromSeconds(1));")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.StreamAsync());")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.Handler);")]
    [InlineData("{|SHLDLY1004:Should.CompleteIn|}(() => service.SaveFastAsync(), TimeSpan.FromSeconds(1));")]
    [InlineData("await {|SHLDLY1004:Should.CompleteIn|}(() => service.SaveFastAsync(), TimeSpan.FromSeconds(1));")]
    public Task ReportsWorkThatIsReturnedButNotRun(string statement) => Verify.Statements(statement);

    [Theory]
    [InlineData("Should.NotThrow(() => service.SaveAsync());")]
    [InlineData("Should.NotThrow(async () => await service.SaveFastAsync());")]
    [InlineData("await Should.NotThrow(() => service.SaveFastAsync());")]
    [InlineData("Should.NotThrow(() => service.SaveFastAsync().AsTask());")]
    [InlineData("Should.NotThrow(service.Handler);")]
    [InlineData("Should.NotThrow(() => service.BuildHandler());")]
    [InlineData("Should.NotThrow(() => { Func<ValueTask> save = () => { return service.SaveFastAsync(); }; });")]
    [InlineData("Should.Throw<Exception>(() => service.SaveFastAsync());")]
    [InlineData("Should.CompleteIn(() => service.SaveAsync(), TimeSpan.FromSeconds(1));")]
    [InlineData("Should.NotThrow(() => known.Name);")]
    public Task IgnoresWorkThatIsRun(string statement) => Verify.Statements(statement);

    [Theory]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => new Library().SaveAsync());")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => new Library().SaveDerivedAsync());")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => new Library().SaveWithDerivedAwaiterAsync());")]
    [InlineData("{|SHLDLY1004:Should.CompleteIn|}(() => new Library().SaveAsync(), TimeSpan.FromSeconds(1));")]
    [InlineData("Should.NotThrow(async () => await new Library().SaveAsync());")]
    // An extension method can make anything awaitable, and that doesn't make every TimeSpan work to wait for.
    [InlineData("Should.NotThrow(() => new Library().Delay());")]
    [InlineData("Should.NotThrow(() => new Library().NotAwaitable());")]
    public Task KnowsAnythingThatCanBeAwaited(string statement) => Verify.Code(Snippet.Around(statement) +
        """

        public class Library
        {
            public LibraryTask SaveAsync() => new();
            public DerivedTask SaveDerivedAsync() => new();
            public TaskWithDerivedAwaiter SaveWithDerivedAwaiterAsync() => new();
            public TimeSpan Delay() => default;
            public HasOtherGetAwaiter NotAwaitable() => new();
        }

        public class LibraryTask
        {
            public System.Runtime.CompilerServices.TaskAwaiter GetAwaiter() => Task.CompletedTask.GetAwaiter();
        }

        public class DerivedTask : LibraryTask { }

        public class TaskWithDerivedAwaiter
        {
            public DerivedAwaiter GetAwaiter() => new();
        }

        public class DerivedAwaiter : Awaiter { }

        public class Awaiter : System.Runtime.CompilerServices.INotifyCompletion
        {
            public bool IsCompleted => true;
            public void GetResult() { }
            public void OnCompleted(Action continuation) { }
        }

        public class HasOtherGetAwaiter
        {
            public Status GetAwaiter() => new();
        }

        public class Status
        {
            public bool IsCompleted => true;
        }

        public static class TimeSpanExtensions
        {
            public static System.Runtime.CompilerServices.TaskAwaiter GetAwaiter(this TimeSpan delay) => Task.Delay(delay).GetAwaiter();
        }
        """);
}
