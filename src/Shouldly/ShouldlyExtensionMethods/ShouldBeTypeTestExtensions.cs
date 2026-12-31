using NotNullAttribute = System.Diagnostics.CodeAnalysis.NotNullAttribute;
using Shouldly.Internals;
using Shouldly.Internals.Failures;

namespace Shouldly;

public static partial class ShouldBeTestExtensions
{
    /// <summary>
    /// Asserts that the actual object is assignable to the type <typeparamref name="T"/>, or is a union that holds
    /// one that is.
    /// </summary>
    /// <returns><paramref name="actual"/>, or what it holds when that is what matched.</returns>
    [return: NotNullIfNotNull(nameof(actual))]
    public static T? ShouldBeAssignableTo<T>(this object? actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        ShouldBeAssignableTo(actual, typeof(T), customMessage, actualExpression);
        return actual is null or T ? (T?)actual : (T?)Unions.Unwrap(actual);
    }

    /// <summary>
    /// Asserts that the actual object is assignable to the specified type, or is a union that holds one that is.
    /// </summary>
    public static void ShouldBeAssignableTo(this object? actual, Type expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!actual.Satisfies(_ => IsAssignableTo(_, expected) ||
                                   (Unions.TryGetContents(_, out var contents) && IsAssignableTo(contents, expected))))
            throw Fail.ShouldBeAssignableTo.With(expected).For(actual, customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the actual object is exactly of the type <typeparamref name="T"/>, or is a union that holds one.
    /// </summary>
    /// <returns><paramref name="actual"/>, or what it holds when that is what matched.</returns>
    public static T ShouldBeOfType<T>([NotNull] this object? actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        ShouldBeOfType(actual, typeof(T), customMessage, actualExpression);
        return actual.GetType() == typeof(T) ? (T)actual : (T)Unions.Unwrap(actual)!;
    }

    /// <summary>
    /// Asserts that the actual object is exactly of the specified type, or is a union that holds one.
    /// </summary>
    public static void ShouldBeOfType([NotNull] this object? actual, Type expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (actual is null ||
            (actual.GetType() != expected && !(Unions.TryGetContents(actual, out var contents) && contents?.GetType() == expected)))
            throw Fail.ShouldBeOfType.With(expected).For(actual, customMessage, actualExpression);
    }

    private static bool IsAssignableTo(object? value, Type expected)
    {
        if (value == null)
        {
            return !expected.IsValueType ||
                   (expected.IsGenericType && expected.GetGenericTypeDefinition() == typeof(Nullable<>));
        }

        return expected.IsInstanceOfType(value);
    }

    /// <summary>
    /// Asserts that the actual object is not assignable to the type <typeparamref name="T"/>.
    /// </summary>
    public static void ShouldNotBeAssignableTo<T>(this object? actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        ShouldNotBeAssignableTo(actual, typeof(T), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the actual object is not assignable to the specified type, nor what it holds when it is a union.
    /// </summary>
    public static void ShouldNotBeAssignableTo(this object? actual, Type expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!actual.Satisfies(_ => !expected.IsInstanceOfType(_) && !expected.IsInstanceOfType(Unions.Unwrap(_))))
            throw Fail.ShouldNotBeAssignableTo.With(expected).For(actual, customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the actual object is not exactly of the type <typeparamref name="T"/>.
    /// </summary>
    public static void ShouldNotBeOfType<T>(this object? actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        ShouldNotBeOfType(actual, typeof(T), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the actual object is not exactly of the specified type, nor what it holds when it is a union.
    /// </summary>
    public static void ShouldNotBeOfType(this object? actual, Type expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!actual.Satisfies(_ => _?.GetType() != expected && Unions.Unwrap(_)?.GetType() != expected))
            throw Fail.ShouldNotBeOfType.With(expected).For(actual, customMessage, actualExpression);
    }
}
