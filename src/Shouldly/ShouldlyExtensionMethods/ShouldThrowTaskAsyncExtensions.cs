using System.ComponentModel;
using Shouldly.Internals.Failures;

namespace Shouldly;

/// <summary>
/// Extension methods for asynchronous exception assertions
/// </summary>
[DebuggerStepThrough]
[ShouldlyMethods]
[EditorBrowsable(EditorBrowsableState.Never)]
public static partial class ShouldThrowAsyncExtensions
{
    /// <summary>
    /// Asynchronously verifies that the Task throws a <typeparamref name="TException"/> exception.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.ThrowAsync, error: true)]
    public static Task<TException> ShouldThrowAsync<TException>(this Task task, string? customMessage = null,
        [CallerArgumentExpression(nameof(task))] string? actualExpression = null)
        where TException : Exception =>
        Should.ThrowAsync<TException>(() => task, customMessage, actualExpression);

    /// <summary>
    /// Asynchronously verifies that the Task throws an exception of the specified type.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.ThrowAsync, error: true)]
    public static Task<Exception> ShouldThrowAsync(this Task task, Type exceptionType, string? customMessage = null,
        [CallerArgumentExpression(nameof(task))] string? actualExpression = null) =>
        Should.ThrowAsync(() => task, exceptionType, customMessage, actualExpression);

    /// <summary>
    /// Asynchronously verifies that the function returning a Task throws an <typeparamref name="TException"/> exception.
    /// </summary>
    public static Task<TException> ShouldThrowAsync<TException>(this Func<Task> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        Should.ThrowAsync<TException>(actual, customMessage, actualExpression);

    /// <summary>
    /// Asynchronously verifies that the function returning a Task throws an exception of the specified type.
    /// </summary>
    public static Task<Exception> ShouldThrowAsync(this Func<Task> actual, Type exceptionType, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        Should.ThrowAsync(actual, exceptionType, customMessage, actualExpression);

    /// <summary>
    /// Asynchronously verifies that the function returning a Task throws an exception of exactly type <typeparamref name="TException"/>.
    /// A derived exception type does not match.
    /// </summary>
    public static Task<TException> ShouldThrowExactlyAsync<TException>(this Func<Task> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        Should.ThrowExactlyAsyncInternal<TException>(actual, customMessage, Fail.ShouldThrowExactlyAsync, actualExpression);
}