using static Shouldly.Tests.CommonWaitDurations;

namespace Shouldly.Tests;

/// <summary>
/// A delegate that returns a null task neither threw nor completed, so every assertion on a task fails and says so.
/// See https://github.com/shouldly/shouldly/issues/1538.
/// </summary>
public class NullTaskTests
{
    private static readonly Func<Task> nullTask = () => null!;
    private static readonly Func<Task<int>> nullTaskOfInt = () => null!;

    // Each is given a null task by a delegate and expects a NullReferenceException, which the code under test never
    // threw. The assertion must not pass on one that Shouldly ran into itself.
    public static readonly TheoryData<string> ThrowForms = new(throwForms.Keys);

    private static Dictionary<string, Func<Task>> throwForms => new()
    {
        ["Throw<T>"] = Sync(() => Should.Throw<NullReferenceException>(nullTask, "context")),
        ["Throw<T> timeout"] = Sync(() => Should.Throw<NullReferenceException>(nullTask, LongWait, "context")),
        ["Throw type"] = Sync(() => Should.Throw(nullTask, typeof(NullReferenceException), "context")),
        ["Throw type timeout"] = Sync(() => Should.Throw(nullTask, LongWait, "context", typeof(NullReferenceException))),
        ["ShouldThrow<T>"] = Sync(() => nullTask.ShouldThrow<NullReferenceException>("context")),
        ["ShouldThrow<T> timeout"] = Sync(() => nullTask.ShouldThrow<NullReferenceException>(LongWait, "context")),
        ["ShouldThrow type"] = Sync(() => nullTask.ShouldThrow("context", typeof(NullReferenceException))),
        ["ShouldThrow type timeout"] = Sync(() => nullTask.ShouldThrow(LongWait, "context", typeof(NullReferenceException))),
        ["ThrowAsync<T>"] = () => Should.ThrowAsync<NullReferenceException>(nullTask, "context"),
        ["ThrowAsync type"] = () => Should.ThrowAsync(nullTask, typeof(NullReferenceException), "context"),
        ["ShouldThrowAsync<T>"] = () => nullTask.ShouldThrowAsync<NullReferenceException>("context"),
        ["ShouldThrowAsync type"] = () => nullTask.ShouldThrowAsync(typeof(NullReferenceException), "context"),
    };

    [Theory]
    [MemberData(nameof(ThrowForms))]
    public async Task ThrowShouldFail(string form)
    {
        var failure = await Should.ThrowAsync<ShouldAssertException>(throwForms[form]);

        ShouldRead(failure, """
            Task `nullTask`
                should throw
            System.NullReferenceException
                but the delegate returned a null task

            Additional Info:
                context
            """);
    }

    public static readonly TheoryData<string> ThrowExactlyForms = new(throwExactlyForms.Keys);

    private static Dictionary<string, Func<Task>> throwExactlyForms => new()
    {
        ["ThrowExactly<T>"] = Sync(() => Should.ThrowExactly<NullReferenceException>(nullTask, "context")),
        ["ThrowExactly<T> timeout"] = Sync(() => Should.ThrowExactly<NullReferenceException>(nullTask, LongWait, "context")),
        ["ShouldThrowExactly<T>"] = Sync(() => nullTask.ShouldThrowExactly<NullReferenceException>("context")),
        ["ShouldThrowExactly<T> timeout"] = Sync(() => nullTask.ShouldThrowExactly<NullReferenceException>(LongWait, "context")),
        ["ThrowExactlyAsync<T>"] = () => Should.ThrowExactlyAsync<NullReferenceException>(nullTask, "context"),
        ["ShouldThrowExactlyAsync<T>"] = () => nullTask.ShouldThrowExactlyAsync<NullReferenceException>("context"),
    };

    [Theory]
    [MemberData(nameof(ThrowExactlyForms))]
    public async Task ThrowExactlyShouldFail(string form)
    {
        var failure = await Should.ThrowAsync<ShouldAssertException>(throwExactlyForms[form]);

        ShouldRead(failure, """
            Task `nullTask`
                should throw exactly
            System.NullReferenceException
                but the delegate returned a null task

            Additional Info:
                context
            """);
    }

    public static readonly TheoryData<string> NotThrowForms = new(notThrowForms.Keys);

    private static Dictionary<string, (string Subject, Func<Task> Run)> notThrowForms => new()
    {
        ["NotThrow"] = ("`nullTask`", Sync(() => Should.NotThrow(nullTask, "context"))),
        ["NotThrow timeout"] = ("`nullTask`", Sync(() => Should.NotThrow(nullTask, LongWait, "context"))),
        ["NotThrow result"] = ("`nullTaskOfInt`", Sync(() => Should.NotThrow(nullTaskOfInt, "context"))),
        ["NotThrow result timeout"] = ("`nullTaskOfInt`", Sync(() => Should.NotThrow(nullTaskOfInt, LongWait, "context"))),
        ["ShouldNotThrow"] = ("Task `nullTask`", Sync(() => nullTask.ShouldNotThrow("context"))),
        ["ShouldNotThrow timeout"] = ("Task `nullTask`", Sync(() => nullTask.ShouldNotThrow(LongWait, "context"))),
        ["ShouldNotThrow result"] = ("Task `nullTaskOfInt`", Sync(() => nullTaskOfInt.ShouldNotThrow("context"))),
        ["ShouldNotThrow result timeout"] = ("Task `nullTaskOfInt`", Sync(() => nullTaskOfInt.ShouldNotThrow(LongWait, "context"))),
        ["NotThrowAsync"] = ("`nullTask`", () => Should.NotThrowAsync(nullTask, "context")),
        ["NotThrowAsync result"] = ("`nullTaskOfInt`", () => Should.NotThrowAsync(nullTaskOfInt, "context")),
        ["ShouldNotThrowAsync"] = ("`nullTask`", () => nullTask.ShouldNotThrowAsync("context")),
        ["ShouldNotThrowAsync result"] = ("`nullTaskOfInt`", () => nullTaskOfInt.ShouldNotThrowAsync("context")),
    };

    [Theory]
    [MemberData(nameof(NotThrowForms))]
    public async Task NotThrowShouldFail(string form)
    {
        var (subject, run) = notThrowForms[form];

        var failure = await Should.ThrowAsync<ShouldAssertException>(run);

        ShouldRead(failure, $"""
            {subject}
                should not throw but the delegate returned a null task

            Additional Info:
                context
            """);
    }

    public static readonly TheoryData<string> NotThrowOfTypeForms = new(notThrowOfTypeForms.Keys);

    private static Dictionary<string, (string Subject, Func<Task> Run)> notThrowOfTypeForms => new()
    {
        ["NotThrow<T>"] = ("`nullTask`", Sync(() => Should.NotThrow<ArgumentException>(nullTask, "context"))),
        ["NotThrow<T> timeout"] = ("`nullTask`", Sync(() => Should.NotThrow<ArgumentException>(nullTask, LongWait, "context"))),
        ["ShouldNotThrow<T>"] = ("Task `nullTask`", Sync(() => nullTask.ShouldNotThrow<ArgumentException>("context"))),
        ["ShouldNotThrow<T> timeout"] = ("Task `nullTask`", Sync(() => nullTask.ShouldNotThrow<ArgumentException>(LongWait, "context"))),
        ["NotThrowAsync<T>"] = ("`nullTask`", () => Should.NotThrowAsync<ArgumentException>(nullTask, "context")),
        ["ShouldNotThrowAsync<T>"] = ("`nullTask`", () => nullTask.ShouldNotThrowAsync<ArgumentException>("context")),
    };

    [Theory]
    [MemberData(nameof(NotThrowOfTypeForms))]
    public async Task NotThrowOfTypeShouldFail(string form)
    {
        var (subject, run) = notThrowOfTypeForms[form];

        var failure = await Should.ThrowAsync<ShouldAssertException>(run);

        ShouldRead(failure, $"""
            {subject}
                should not throw
            System.ArgumentException
                but the delegate returned a null task

            Additional Info:
                context
            """);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompleteInShouldFailForDelegate(bool genericTask)
    {
        var failure = Should.Throw<ShouldAssertException>(() =>
        {
            if (genericTask)
                Should.CompleteIn(nullTaskOfInt, LongWait, "context");
            else
                Should.CompleteIn(nullTask, LongWait, "context");
        });

        // It didn't time out.
        failure.ShouldNotBeOfType<ShouldCompleteInException>();
        ShouldRead(failure, $"""

            Task
                should complete in
            {LongWait}
                but the delegate returned a null task

            Additional Info:
                context
            """);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompleteInShouldFailForTask(bool genericTask)
    {
        var failure = Should.Throw<ShouldAssertException>(() =>
        {
            if (genericTask)
                Should.CompleteIn((Task<int>)null!, LongWait, "context");
            else
                Should.CompleteIn((Task)null!, LongWait, "context");
        });

        failure.ShouldNotBeOfType<ShouldCompleteInException>();
        ShouldRead(failure, $"""

            Task
                should complete in
            {LongWait}
                but was null

            Additional Info:
                context
            """);
    }

    [Fact]
    public async Task ThrowShouldStillPassWhenAwaitingANullTaskThrows()
    {
        // The code under test awaits the null task here, so the exception is its own.
        Func<Task> awaitsNullTask = async () => await nullTask();

        Should.Throw<NullReferenceException>(awaitsNullTask);
        Should.Throw(awaitsNullTask, typeof(NullReferenceException));
        Should.ThrowExactly<NullReferenceException>(awaitsNullTask);
        await Should.ThrowAsync<NullReferenceException>(awaitsNullTask);
        await Should.ThrowAsync(awaitsNullTask, typeof(NullReferenceException));
        await Should.ThrowExactlyAsync<NullReferenceException>(awaitsNullTask);
    }

    private static Func<Task> Sync(Action assertion) =>
        () =>
        {
            assertion();
            return Task.CompletedTask;
        };

    private static void ShouldRead(ShouldAssertException failure, string message)
    {
        failure.InnerException.ShouldBeNull();
        failure.Message.ShouldBe(message, StringCompareShould.IgnoreLineEndings);
    }
}
