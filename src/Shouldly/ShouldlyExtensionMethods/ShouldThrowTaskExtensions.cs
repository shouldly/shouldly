using System.ComponentModel;
using Shouldly.Internals.Failures;

namespace Shouldly;

/// <summary>
/// Extension methods for task-based exception assertions
/// </summary>
[DebuggerStepThrough]
[ShouldlyMethods]
[EditorBrowsable(EditorBrowsableState.Never)]
public static partial class ShouldThrowTaskExtensions
{
    /// <summary>
    /// Verifies that the Task throws a <typeparamref name="TException"/> exception.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static TException ShouldThrow<TException>(this Task actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception
    {
        return ShouldThrow<TException>(() => actual, customMessage, actualExpression);
    }

    /// <summary>
    /// Verifies that the Task throws an exception of the specified type.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static Exception ShouldThrow(this Task actual, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        return ShouldThrow(() => actual, exceptionType, actualExpression);
    }

    /// <summary>
    /// Verifies that the Task throws an exception of the specified type with a custom message.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static Exception ShouldThrow(this Task actual, string? customMessage, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        return ShouldThrow(() => actual, customMessage, exceptionType, actualExpression);
    }

    /// <summary>
    /// Verifies that the function returning a Task throws a <typeparamref name="TException"/> exception.
    /// </summary>
    public static TException ShouldThrow<TException>(this Func<Task> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        ShouldThrow<TException>(actual, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, actualExpression);

    /// <summary>
    /// Verifies that the function returning a Task throws an exception of the specified type.
    /// </summary>
    public static Exception ShouldThrow(this Func<Task> actual, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldThrow(actual, null, exceptionType, actualExpression);

    /// <summary>
    /// Verifies that the function returning a Task throws an exception of the specified type with a custom message.
    /// </summary>
    public static Exception ShouldThrow(this Func<Task> actual, string? customMessage, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldThrow(actual, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, exceptionType, actualExpression);

    /// <summary>
    /// Verifies that the Task throws a <typeparamref name="TException"/> exception within the specified timeout.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static TException ShouldThrow<TException>(this Task actual, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception
    {
        return ShouldThrow<TException>(() => actual, timeoutAfter, customMessage, actualExpression);
    }

    /// <summary>
    /// Verifies that the Task throws an exception of the specified type within the specified timeout.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static Exception ShouldThrow(this Task actual, TimeSpan timeoutAfter, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        return ShouldThrow(() => actual, timeoutAfter, exceptionType, actualExpression);
    }

    /// <summary>
    /// Verifies that the Task throws an exception of the specified type within the specified timeout with a custom message.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static Exception ShouldThrow(this Task actual, TimeSpan timeoutAfter, string? customMessage, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        return ShouldThrow(() => actual, timeoutAfter, customMessage, exceptionType, actualExpression);
    }

    /// <summary>
    /// Verifies that the function returning a Task throws a <typeparamref name="TException"/> exception within the specified timeout.
    /// </summary>
    public static TException ShouldThrow<TException>(this Func<Task> actual, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        Should.ThrowInternal<TException>(actual, timeoutAfter, customMessage, Fail.ShouldThrow, actualExpression);

    /// <summary>
    /// Verifies that the function returning a Task throws an exception of the specified type within the specified timeout.
    /// </summary>
    public static Exception ShouldThrow(this Func<Task> actual, TimeSpan timeoutAfter, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldThrow(actual, timeoutAfter, null, exceptionType, actualExpression);

    /// <summary>
    /// Verifies that the function returning a Task throws an exception of the specified type within the specified timeout with a custom message.
    /// </summary>
    public static Exception ShouldThrow(this Func<Task> actual, TimeSpan timeoutAfter, string? customMessage, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        Should.ThrowInternal(actual, timeoutAfter, customMessage, exceptionType, Fail.ShouldThrow, actualExpression);

    /// <summary>
    /// Verifies that the function returning a Task throws an exception of exactly type <typeparamref name="TException"/>.
    /// A derived exception type does not match.
    /// </summary>
    public static TException ShouldThrowExactly<TException>(this Func<Task> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        Should.ThrowExactlyInternal<TException>(actual, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.ShouldThrowExactly, actualExpression);

    /// <summary>
    /// Verifies that the function returning a Task throws an exception of exactly type <typeparamref name="TException"/> within the specified timeout.
    /// A derived exception type does not match.
    /// </summary>
    public static TException ShouldThrowExactly<TException>(this Func<Task> actual, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        Should.ThrowExactlyInternal<TException>(actual, timeoutAfter, customMessage, Fail.ShouldThrowExactly, actualExpression);

    /// <summary>
    /// Verifies that the Task completes without throwing any exceptions.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static void ShouldNotThrow(this Task action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        Should.NotThrowInternal(() => action, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.ShouldNotThrow, actualExpression);
    }

    /// <summary>
    /// Verifies that the Task completes without throwing any exceptions and returns the result.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static T ShouldNotThrow<T>(this Task<T> action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        return ShouldNotThrow(() => action, customMessage, actualExpression);
    }

    /// <summary>
    /// Verifies that the function returning a Task completes without throwing any exceptions.
    /// </summary>
    public static void ShouldNotThrow(this Func<Task> action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        Should.NotThrowInternal(action, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.ShouldNotThrow, actualExpression);
    }

    /// <summary>
    /// Verifies that the Task completes without throwing any exceptions within the specified timeout.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static void ShouldNotThrow(this Task action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        ShouldNotThrow(() => action, timeoutAfter, customMessage, actualExpression);
    }

    /// <summary>
    /// Verifies that the function returning a Task completes without throwing any exceptions within the specified timeout.
    /// </summary>
    public static void ShouldNotThrow(this Func<Task> action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        Should.NotThrowInternal(action, timeoutAfter, customMessage, Fail.ShouldNotThrow, actualExpression);
    }

    /// <summary>
    /// Verifies that the function returning a Task does not throw an exception of type <typeparamref name="TException"/>.
    /// Exceptions of other types are not caught and will propagate to the caller.
    /// </summary>
    public static void ShouldNotThrow<TException>(this Func<Task> action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
        where TException : Exception =>
        Should.NotThrowInternal<TException>(action, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.ShouldNotThrow, actualExpression);

    /// <summary>
    /// Verifies that the function returning a Task does not throw an exception of type <typeparamref name="TException"/>
    /// within the specified timeout. Exceptions of other types are not caught and will propagate to the caller.
    /// </summary>
    public static void ShouldNotThrow<TException>(this Func<Task> action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
        where TException : Exception =>
        Should.NotThrowInternal<TException>(action, timeoutAfter, customMessage, Fail.ShouldNotThrow, actualExpression);

    /// <summary>
    /// Verifies that the function returning a Task completes without throwing any exceptions and returns the result.
    /// </summary>
    public static T ShouldNotThrow<T>(this Func<Task<T>> action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null) =>
        Should.NotThrowInternal(action, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.ShouldNotThrow, actualExpression);

    /// <summary>
    /// Verifies that the Task completes without throwing any exceptions within the specified timeout and returns the result.
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static T ShouldNotThrow<T>(this Task<T> action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null) =>
        ShouldNotThrow(() => action, timeoutAfter, customMessage, actualExpression);

    /// <summary>
    /// Verifies that the function returning a Task completes without throwing any exceptions within the specified timeout and returns the result.
    /// </summary>
    public static T ShouldNotThrow<T>(this Func<Task<T>> action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null) =>
        Should.NotThrowInternal(action, timeoutAfter, customMessage, Fail.ShouldNotThrow, actualExpression);
}
