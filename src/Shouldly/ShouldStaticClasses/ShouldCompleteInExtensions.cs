using System.Runtime.ExceptionServices;
using Shouldly.Internals.Failures;

namespace Shouldly;

/// <summary>
/// Static class providing assertion methods for Shouldly
/// </summary>
public static partial class Should
{
    /// <summary>
    /// Asserts that the given action completes within the specified timeout.
    /// </summary>
    /// <param name="action">The action to execute.</param>
    /// <param name="timeout">The maximum time allowed for the action to complete.</param>
    /// <param name="customMessage">Optional custom message to use if the assertion fails.</param>
    /// <param name="actualExpression">The source-level expression of the actual argument captured at the call site via <see cref="CallerArgumentExpressionAttribute"/>.</param>
    /// <exception cref="ShouldCompleteInException">Thrown when the action does not complete within the specified timeout.</exception>
    public static void CompleteIn(Action action, TimeSpan timeout, string? customMessage = null,
        [CallerArgumentExpression(nameof(action))] string? actualExpression = null)
    {
        var actual = Task.Factory.StartNew(action, CancellationToken.None, TaskCreationOptions.None,
            TaskScheduler.Default);
        CompleteInInternal(actual, timeout, customMessage, "Delegate", actualExpression);
    }

    /// <summary>
    /// Asserts that the given function completes within the specified timeout and returns its result.
    /// </summary>
    /// <typeparam name="T">The type of the result returned by the function.</typeparam>
    /// <param name="function">The function to execute.</param>
    /// <param name="timeout">The maximum time allowed for the function to complete.</param>
    /// <param name="customMessage">Optional custom message to use if the assertion fails.</param>
    /// <param name="actualExpression">The source-level expression of the actual argument captured at the call site via <see cref="CallerArgumentExpressionAttribute"/>.</param>
    /// <returns>The result of the function if it completes within the timeout.</returns>
    /// <exception cref="ShouldCompleteInException">Thrown when the function does not complete within the specified timeout.</exception>
    public static T CompleteIn<T>(Func<T> function, TimeSpan timeout, string? customMessage = null,
        [CallerArgumentExpression(nameof(function))] string? actualExpression = null)
    {
        var actual = Task.Factory.StartNew(function, CancellationToken.None, TaskCreationOptions.None,
            TaskScheduler.Default);
        CompleteInInternal(actual, timeout, customMessage, "Delegate", actualExpression);
        return actual.Result;
    }

    /// <summary>
    /// Asserts that the given asynchronous function completes within the specified timeout.
    /// </summary>
    /// <param name="actual">The asynchronous function to execute.</param>
    /// <param name="timeout">The maximum time allowed for the function to complete.</param>
    /// <param name="customMessage">Optional custom message to use if the assertion fails.</param>
    /// <param name="actualExpression">The source-level expression of the actual argument captured at the call site via <see cref="CallerArgumentExpressionAttribute"/>.</param>
    /// <exception cref="ShouldCompleteInException">Thrown when the function does not complete within the specified timeout.</exception>
    public static void CompleteIn(Func<Task> actual, TimeSpan timeout, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        // Drop the sync context so continuations will not post to it, causing a deadlock
        using (Utils.WithSynchronizationContext(null))
        {
            var task = actual() ?? throw Fail.CompleteIn.WithNullTaskFromDelegate(timeout).ForDelegate(customMessage, actualExpression.NormalizeDelegateExpression());
            CompleteInInternal(task, timeout, customMessage, "Task", actualExpression);
        }
    }

    /// <summary>
    /// Asserts that the given asynchronous function completes within the specified timeout and returns its result.
    /// </summary>
    /// <typeparam name="T">The type of the result returned by the asynchronous function.</typeparam>
    /// <param name="actual">The asynchronous function to execute.</param>
    /// <param name="timeout">The maximum time allowed for the function to complete.</param>
    /// <param name="customMessage">Optional custom message to use if the assertion fails.</param>
    /// <param name="actualExpression">The source-level expression of the actual argument captured at the call site via <see cref="CallerArgumentExpressionAttribute"/>.</param>
    /// <returns>The result of the asynchronous function if it completes within the timeout.</returns>
    /// <exception cref="ShouldCompleteInException">Thrown when the function does not complete within the specified timeout.</exception>
    public static T CompleteIn<T>(Func<Task<T>> actual, TimeSpan timeout, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        // Drop the sync context so continuations will not post to it, causing a deadlock
        using (Utils.WithSynchronizationContext(null))
        {
            var task = actual() ?? throw Fail.CompleteIn.WithNullTaskFromDelegate(timeout).ForDelegate(customMessage, actualExpression.NormalizeDelegateExpression());
            CompleteInInternal(task, timeout, customMessage, "Task", actualExpression);
            return task.Result;
        }
    }

    /// <summary>
    /// Asserts that the given task completes within the specified timeout.
    /// </summary>
    /// <param name="actual">The task to wait for completion.</param>
    /// <param name="timeout">The maximum time allowed for the task to complete.</param>
    /// <param name="customMessage">Optional custom message to use if the assertion fails.</param>
    /// <param name="actualExpression">The source-level expression of the actual argument captured at the call site via <see cref="CallerArgumentExpressionAttribute"/>.</param>
    /// <exception cref="ShouldCompleteInException">Thrown when the task does not complete within the specified timeout.</exception>
    public static void CompleteIn(Task actual, TimeSpan timeout, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        CompleteInInternal(actual, timeout, customMessage, "Task", actualExpression);
    }

    /// <summary>
    /// Asserts that the given task completes within the specified timeout and returns its result.
    /// </summary>
    /// <typeparam name="T">The type of the result returned by the task.</typeparam>
    /// <param name="actual">The task to wait for completion.</param>
    /// <param name="timeout">The maximum time allowed for the task to complete.</param>
    /// <param name="customMessage">Optional custom message to use if the assertion fails.</param>
    /// <param name="actualExpression">The source-level expression of the actual argument captured at the call site via <see cref="CallerArgumentExpressionAttribute"/>.</param>
    /// <returns>The result of the task if it completes within the timeout.</returns>
    /// <exception cref="ShouldCompleteInException">Thrown when the task does not complete within the specified timeout.</exception>
    public static T CompleteIn<T>(Task<T> actual, TimeSpan timeout, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        CompleteInInternal(actual, timeout, customMessage, "Task", actualExpression);
        return actual.Result;
    }

    private static void CompleteInInternal(Task? actual, TimeSpan timeout, string? customMessage, string what, string? actualExpression = null)
    {
        actualExpression = actualExpression.NormalizeDelegateExpression();
        if (actual is null)
            throw Fail.CompleteIn.WithNoTask(timeout).ForDelegate(customMessage, actualExpression);

        try
        {
            actual.TimeoutAfter(timeout).Wait();
        }
        catch (AggregateException ae)
        {
            var flattened = ae.Flatten();
            if (flattened.InnerExceptions.Count != 1)
                throw;

            var inner = flattened.InnerException!;
            // When exception is a timeout exception we can provide a better error, otherwise rethrow
            if (inner is ShouldlyTimeoutException exception)
            {
                var message = Fail.CompleteIn.With(what, timeout).Text(null, customMessage, actualExpression);
                throw new ShouldCompleteInException(message, exception);
            }

            // The timeout proxy turns cancellation into a new TaskCanceledException,
            // so rethrow the task's own exception to keep the original instance
            if (actual.IsCanceled)
                actual.GetAwaiter().GetResult();

            ExceptionDispatchInfo.Capture(inner).Throw();
        }
    }
}