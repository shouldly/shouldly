using Shouldly.Internals;
using Shouldly.Internals.Failures;

namespace Shouldly;

public static partial class ShouldBeEnumerableTestExtensions
{
    // These overloads are marked as the lowest overload-resolution priority on
    // purpose, as the span ShouldBe overloads are. From C# 14, arrays and strings
    // gain an implicit span conversion for extension-method receivers, which C#
    // prefers over their conversion to IEnumerable<T>, so `someArray.ShouldContain(x)`
    // would otherwise bind here rather than to the IEnumerable<T> overload. Demoting
    // the span overloads means a genuine span (which isn't an IEnumerable<T>) still
    // selects them, while arrays/strings keep their existing overloads and behaviour.
    //
    // The compiler only weighs priorities between overloads declared in the same
    // type, so these must stay in this class, alongside the IEnumerable<T> ones.

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains the expected value, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this ReadOnlySpan<T> actual, T expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!Membership.Contains(actual, expected))
            throw Fail.ShouldContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains the expected value, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this Span<T> actual, T expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!Membership.Contains(actual, expected))
            throw Fail.ShouldContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains the expected value using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this ReadOnlySpan<T> actual, T expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!Membership.Contains(actual, expected, comparer))
            throw Fail.ShouldContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains the expected value using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this Span<T> actual, T expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!Membership.Contains(actual, expected, comparer))
            throw Fail.ShouldContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> does not contain the expected value, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this ReadOnlySpan<T> actual, T expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (Membership.Contains(actual, expected))
            throw Fail.ShouldNotContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> does not contain the expected value, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this Span<T> actual, T expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (Membership.Contains(actual, expected))
            throw Fail.ShouldNotContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> does not contain the expected value using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this ReadOnlySpan<T> actual, T expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (Membership.Contains(actual, expected, comparer))
            throw Fail.ShouldNotContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> does not contain the expected value using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this Span<T> actual, T expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (Membership.Contains(actual, expected, comparer))
            throw Fail.ShouldNotContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }
}
