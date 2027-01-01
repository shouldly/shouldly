using System.ComponentModel;
using Shouldly.Internals.Failures;

namespace Shouldly;

/// <summary>
/// Extension methods for asynchronous exception assertions
/// </summary>
[DebuggerStepThrough]
[ShouldlyMethods]
[EditorBrowsable(EditorBrowsableState.Never)]
public static partial class ShouldNotThrowTaskAsyncExtensions
{
    /// <summary>
    /// Asynchronously verifies that the Task completes without throwing any exceptions.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.NotThrowAsync, error: true)]
    public static Task ShouldNotThrowAsync(this Task task, string? customMessage = null,
        [CallerArgumentExpression(nameof(task))] string? actualExpression = null) =>
        Should.NotThrowAsync(() => task, customMessage, actualExpression);

    /// <summary>
    /// Asynchronously verifies that the function returning a Task completes without throwing any exceptions.
    /// </summary>
    public static Task ShouldNotThrowAsync(this Func<Task> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        Should.NotThrowAsync(actual, customMessage, actualExpression);

    /// <summary>
    /// Asynchronously verifies that the function returning a Task completes without throwing any exceptions and returns the result.
    /// </summary>
    public static Task<T> ShouldNotThrowAsync<T>(this Func<Task<T>> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        Should.NotThrowAsync(actual, customMessage, actualExpression);

    /// <summary>
    /// Asynchronously verifies that the function returning a Task does not throw an exception of type <typeparamref name="TException"/>.
    /// Exceptions of other types are not caught and will propagate to the caller.
    /// </summary>
    public static Task ShouldNotThrowAsync<TException>(this Func<Task> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        Should.NotThrowAsyncInternal<TException>(actual, customMessage, Fail.ShouldNotThrowAsync, actualExpression);
}