using System.Runtime.ExceptionServices;
using JetBrains.Annotations;
using Shouldly.Internals.Failures;

namespace Shouldly;

public static partial class Should
{
    /// <summary>
    /// Verifies that the provided task throws an exception of type <typeparamref name="TException"/>
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static TException Throw<TException>(Task actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception
    {
        return ThrowInternal<TException>(() => actual, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.Throw, actualExpression);
    }

    /// <summary>
    /// Verifies that the provided task throws an exception of the specified type
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static Exception Throw(Task actual, Type exceptionType, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ThrowInternal(() => actual, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, exceptionType, Fail.Throw, actualExpression);

    /// <summary>
    /// Verifies that the provided task function throws an exception of type <typeparamref name="TException"/>
    /// </summary>
    public static TException Throw<TException>([InstantHandle] Func<Task> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        ThrowInternal<TException>(actual, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.Throw, actualExpression);

    /// <summary>
    /// Verifies that the provided task function throws an exception of the specified type
    /// </summary>
    public static Exception Throw([InstantHandle] Func<Task> actual, Type exceptionType, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ThrowInternal(actual, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, exceptionType, Fail.Throw, actualExpression);

    /// <summary>
    /// Verifies that the provided task throws an exception of type <typeparamref name="TException"/> within the specified timeout
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static TException Throw<TException>(Task actual, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        ThrowInternal<TException>(() => actual, timeoutAfter, customMessage, Fail.Throw, actualExpression);

    /// <summary>
    /// Verifies that the provided task throws an exception of the specified type within the specified timeout
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static Exception Throw(Task actual, TimeSpan timeoutAfter, Type exceptionType, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        return ThrowInternal(() => actual, timeoutAfter, customMessage, exceptionType, Fail.Throw, actualExpression);
    }

    /// <summary>
    /// Verifies that the provided task function throws an exception of type <typeparamref name="TException"/> within the specified timeout
    /// </summary>
    public static TException Throw<TException>([InstantHandle] Func<Task> actual, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        ThrowInternal<TException>(actual, timeoutAfter, customMessage, Fail.Throw, actualExpression);

    [DebuggerDisableUserUnhandledExceptions]
    internal static TException ThrowInternal<TException>(
        [InstantHandle] Func<Task> actual, TimeSpan timeoutAfter,
        string? customMessage,
        ThrowFailure failure,
        string? actualExpression = null)
        where TException : Exception
    {
        actualExpression = actualExpression.NormalizeDelegateExpression();
        var e = RunAndCaptureException(actual, timeoutAfter, customMessage, actualExpression, failure.WithNullTask(typeof(TException)));
        if (e == null)
            throw failure.With(typeof(TException), thrown: null, isTask: true).ForDelegate(customMessage, actualExpression);

        if (e is TException exception)
            return exception;

        throw failure.With(typeof(TException), e, isTask: true).ForDelegate(customMessage, actualExpression, inner: e);
    }

    /// <summary>
    /// Verifies that the provided task function throws an exception of the specified type within the specified timeout
    /// </summary>
    public static Exception Throw([InstantHandle] Func<Task> actual, TimeSpan timeoutAfter, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ThrowInternal(actual, timeoutAfter, null, exceptionType, Fail.Throw, actualExpression);

    /// <summary>
    /// Verifies that the provided task function throws an exception of the specified type within the specified timeout
    /// </summary>
    public static Exception Throw([InstantHandle] Func<Task> actual, TimeSpan timeoutAfter, string? customMessage, Type exceptionType,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ThrowInternal(actual, timeoutAfter, customMessage, exceptionType, Fail.Throw, actualExpression);

    [DebuggerDisableUserUnhandledExceptions]
    internal static Exception ThrowInternal(
        [InstantHandle] Func<Task> actual, TimeSpan timeoutAfter,
        string? customMessage,
        Type exceptionType,
        ThrowFailure failure,
        string? actualExpression = null)
    {
        actualExpression = actualExpression.NormalizeDelegateExpression();
        var e = RunAndCaptureException(actual, timeoutAfter, customMessage, actualExpression, failure.WithNullTask(exceptionType));
        if (e == null)
            throw failure.With(exceptionType, thrown: null, isTask: true).ForDelegate(customMessage, actualExpression);

        if (exceptionType.IsInstanceOfType(e))
            return e;

        throw failure.With(exceptionType, e, isTask: true).ForDelegate(customMessage, actualExpression, inner: e);
    }

    /// <summary>
    /// Verifies that the provided task function throws an exception of exactly type <typeparamref name="TException"/>.
    /// A derived exception type does not match.
    /// </summary>
    public static TException ThrowExactly<TException>([InstantHandle] Func<Task> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        ThrowExactlyInternal<TException>(actual, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.ThrowExactly, actualExpression);

    /// <summary>
    /// Verifies that the provided task function throws an exception of exactly type <typeparamref name="TException"/> within the specified timeout.
    /// A derived exception type does not match.
    /// </summary>
    public static TException ThrowExactly<TException>([InstantHandle] Func<Task> actual, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        ThrowExactlyInternal<TException>(actual, timeoutAfter, customMessage, Fail.ThrowExactly, actualExpression);

    [DebuggerDisableUserUnhandledExceptions]
    internal static TException ThrowExactlyInternal<TException>(
        [InstantHandle] Func<Task> actual, TimeSpan timeoutAfter,
        string? customMessage,
        ThrowFailure failure,
        string? actualExpression = null)
        where TException : Exception
    {
        actualExpression = actualExpression.NormalizeDelegateExpression();
        var e = RunAndCaptureException(actual, timeoutAfter, customMessage, actualExpression, failure.WithNullTask(typeof(TException)));
        if (e == null)
            throw failure.With(typeof(TException), thrown: null, isTask: true).ForDelegate(customMessage, actualExpression);

        if (e.GetType() == typeof(TException))
            return (TException)e;

        throw failure.With(typeof(TException), e, isTask: true).ForDelegate(customMessage, actualExpression, inner: e);
    }

    /// <summary>
    /// Runs the delegate and waits for its task, returning the exception the way <c>await</c> would surface it,
    /// or null if it completed. An <see cref="AggregateException"/> thrown by the code under test is returned as is.
    /// </summary>
    private static Exception? RunAndCaptureException(Func<Task> actual, TimeSpan timeoutAfter, string? customMessage, string? actualExpression, FailureMessage nullTask)
    {
        // Drop the sync context so continuations will not post to it, causing a deadlock
        using (Utils.WithSynchronizationContext(null))
        {
            Task? task;
            try
            {
                task = actual();
            }
            catch (Exception e)
            {
                return e;
            }

            // Fail here rather than return an exception, which the caller could mistake for one the code threw
            if (task == null)
                throw nullTask.ForDelegate(customMessage, actualExpression);

            try
            {
                CompleteInInternal(task, timeoutAfter, customMessage, "Task", nameof(actual));
            }
            catch (Exception exception) when (exception is ShouldCompleteInException or ShouldlyTimeoutException)
            {
                throw;
            }
            catch (Exception e)
            {
                // CompleteInInternal flattens the task's exceptions, which would unwrap an AggregateException
                // the code itself threw; take the task's exception directly instead
                return task.IsFaulted ? task.Exception!.InnerException! : e;
            }

            return null;
        }
    }

    /// <summary>
    /// Verifies that the provided task does not throw any exceptions
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static void NotThrow(Task action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        NotThrowInternal(() => action, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.NotThrow, actualExpression);
    }

    /// <summary>
    /// Verifies that the provided task does not throw any exceptions and returns its result
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static T NotThrow<T>(Task<T> action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        return NotThrowInternal(() => action, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.NotThrow, actualExpression);
    }

    /// <summary>
    /// Verifies that the provided task function does not throw any exceptions
    /// </summary>
    public static void NotThrow([InstantHandle] Func<Task> action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        NotThrowInternal(action, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.NotThrow, actualExpression);
    }

    /// <summary>
    /// Verifies that the provided task does not throw any exceptions within the specified timeout
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static void NotThrow(Task action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        NotThrowInternal(() => action, timeoutAfter, customMessage, Fail.NotThrow, actualExpression);
    }

    /// <summary>
    /// Verifies that the provided task function does not throw any exceptions within the specified timeout
    /// </summary>
    public static void NotThrow([InstantHandle] Func<Task> action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        NotThrowInternal(action, timeoutAfter, customMessage, Fail.NotThrow, actualExpression);
    }

    [DebuggerDisableUserUnhandledExceptions]
    internal static void NotThrowInternal(
        [InstantHandle] Func<Task> action, TimeSpan timeoutAfter,
        string? customMessage,
        NotThrowFailure failure,
        string? actualExpression = null)
    {
        actualExpression = actualExpression.NormalizeDelegateExpression();
        Task? task = null;
        try
        {
            // Drop the sync context so continuations will not post to it, causing a deadlock
            using (Utils.WithSynchronizationContext(null))
            {
                task = action();
                if (task != null)
                    CompleteInInternal(task, timeoutAfter, customMessage, "Task", actualExpression);
            }
        }
        catch (Exception exception) when (exception is ShouldCompleteInException or ShouldlyTimeoutException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var reported = (ex as AggregateException)?.InnerException ?? ex;

            throw failure.With(reported.GetType(), reported.Message, isTask: true).ForDelegate(customMessage, actualExpression, inner: OwnExceptionOf(task) ?? ex);
        }

        if (task == null)
            throw failure.WithNullTask().ForDelegate(customMessage, actualExpression);
    }

    /// <summary>
    /// Verifies that the provided task function does not throw an exception of type <typeparamref name="TException"/>.
    /// Exceptions of other types are not caught and will propagate to the caller.
    /// </summary>
    public static void NotThrow<TException>([InstantHandle] Func<Task> action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
        where TException : Exception =>
        NotThrowInternal<TException>(action, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.NotThrow, actualExpression);

    /// <summary>
    /// Verifies that the provided task function does not throw an exception of type <typeparamref name="TException"/>
    /// within the specified timeout. Exceptions of other types are not caught and will propagate to the caller.
    /// </summary>
    public static void NotThrow<TException>([InstantHandle] Func<Task> action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
        where TException : Exception =>
        NotThrowInternal<TException>(action, timeoutAfter, customMessage, Fail.NotThrow, actualExpression);

    [DebuggerDisableUserUnhandledExceptions]
    internal static void NotThrowInternal<TException>(
        [InstantHandle] Func<Task> action, TimeSpan timeoutAfter,
        string? customMessage,
        NotThrowFailure failure,
        string? actualExpression = null)
        where TException : Exception
    {
        actualExpression = actualExpression.NormalizeDelegateExpression();
        var exception = RunAndCaptureException(action, timeoutAfter, customMessage, actualExpression, failure.WithNullTask(typeof(TException)));
        if (exception is TException disallowed)
            throw failure.WithDisallowed(typeof(TException), disallowed, isTask: true).ForDelegate(customMessage, actualExpression, inner: disallowed);

        if (exception != null)
            ExceptionDispatchInfo.Capture(exception).Throw();
    }

    /// <summary>
    /// Verifies that the provided task function does not throw any exceptions and returns its result
    /// </summary>
    public static T NotThrow<T>([InstantHandle] Func<Task<T>> action, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null) =>
        NotThrowInternal(action, ShouldlyConfiguration.DefaultTaskTimeout, customMessage, Fail.NotThrow, actualExpression);

    /// <summary>
    /// Verifies that the provided task does not throw any exceptions within the specified timeout and returns its result
    /// </summary>
    [Obsolete(TaskOverloadObsolescence.Message, error: true)]
    public static T NotThrow<T>(Task<T> action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null) =>
        NotThrowInternal(() => action, timeoutAfter, customMessage, Fail.NotThrow, actualExpression);

    /// <summary>
    /// Verifies that the provided task function does not throw any exceptions within the specified timeout and returns its result
    /// </summary>
    public static T NotThrow<T>([InstantHandle] Func<Task<T>> action, TimeSpan timeoutAfter, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null) =>
        NotThrowInternal(action, timeoutAfter, customMessage, Fail.NotThrow, actualExpression);

    [DebuggerDisableUserUnhandledExceptions]
    internal static T NotThrowInternal<T>(
        [InstantHandle] Func<Task<T>> action, TimeSpan timeoutAfter,
        [InstantHandle] string? customMessage,
        NotThrowFailure failure,
        string? actualExpression = null)
    {
        actualExpression = actualExpression.NormalizeDelegateExpression();
        Task<T>? task = null;
        try
        {
            // Drop the sync context so continuations will not post to it, causing a deadlock
            using (Utils.WithSynchronizationContext(null))
            {
                task = action();
                if (task != null)
                {
                    CompleteInInternal(task, timeoutAfter, customMessage, "Task", actualExpression);
                    return task.Result;
                }
            }
        }
        catch (Exception exception) when (exception is ShouldCompleteInException or ShouldlyTimeoutException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var reported = (ex as AggregateException)?.InnerException ?? ex;

            throw failure.With(reported.GetType(), reported.Message, isTask: true).ForDelegate(customMessage, actualExpression, inner: OwnExceptionOf(task) ?? ex);
        }

        throw failure.WithNullTask().ForDelegate(customMessage, actualExpression);
    }

    // CompleteIn unwraps an AggregateException the code failed the task with, so the exception is taken from the task.
    private static Exception? OwnExceptionOf(Task? task) =>
        task is { IsFaulted: true, Exception.InnerExceptions: [var only] } ? only : null;
}
