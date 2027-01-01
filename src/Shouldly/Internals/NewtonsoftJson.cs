using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Shouldly.Internals;

/// <summary>
/// Compares two values of Newtonsoft.Json by <c>JToken.DeepEquals</c>, as if an equality rule had been registered for
/// them. A <c>JToken</c> enumerates its children, and a single value has none, so by their items any two single values
/// would be equal, and an assertion on them would pass whatever they hold.
/// </summary>
/// <remarks>
/// Shouldly doesn't reference Newtonsoft.Json. That this method exists is all it knows of it, and an equality rule
/// registered for tokens decides first.
/// </remarks>
static class NewtonsoftJson
{
    private const string TokenTypeName = "Newtonsoft.Json.Linq.JToken";
    private const string DeepEqualsName = "DeepEquals";
    private const string FormattingTypeName = "Newtonsoft.Json.Formatting";
    private const string ConverterTypeName = "Newtonsoft.Json.JsonConverter";

    private static readonly ConcurrentDictionary<Type, Type?> TokenTypeByType = new();
    private static readonly ConcurrentDictionary<Type, MethodInfo?> DeepEqualsByTokenType = new();
    private static readonly ConcurrentDictionary<Type, Func<object, string?>?> FormatterByTokenType = new();

    public static bool IsToken(object value) => TokenTypeOf(value) is not null;

    /// <summary>The compact JSON text of a <c>JToken</c>, or null when <paramref name="value"/> isn't one.</summary>
    public static string? TextOf(object value)
    {
        if (TokenTypeOf(value) is not { } tokenType)
            return null;

        var formatter = FormatterByTokenType.GetOrAdd(tokenType, static type => FindFormatter(type));
        return formatter?.Invoke(value);
    }

    /// <summary>
    /// When both values are tokens, sets <paramref name="tokenType"/> to <c>JToken</c> and <paramref name="result"/> to
    /// whether they are the same JSON, and returns <c>true</c>.
    /// </summary>
    /// <exception cref="NotSupportedException"><c>JToken.DeepEquals</c> isn't there to call.</exception>
    public static bool TryEquals(object expected, object actual, [NotNullWhen(true)] out Type? tokenType, out bool result)
    {
        result = false;
        tokenType = TokenTypeOf(expected);
        if (tokenType is null || TokenTypeOf(actual) is not { } actualTokenType)
        {
            tokenType = null;
            return false;
        }

        // From two copies of the library, neither of which can compare the other's.
        if (actualTokenType != tokenType)
            return true;

        // Going on without it would let any two single values pass as equal.
        var deepEquals = DeepEqualsByTokenType.GetOrAdd(tokenType, static type => FindDeepEquals(type)) ??
            throw new NotSupportedException(
                $"Shouldly compares Newtonsoft.Json tokens by {TokenTypeName}.{DeepEqualsName}, and can't find it in {tokenType.Assembly.FullName}. " +
                "Trimming may have removed it. Register the method before any test runs, which also keeps it: " +
                "ShouldlyConfiguration.UseEquality<JToken>(JToken.DeepEquals);");

        result = Invoke(deepEquals, expected, actual);
        return true;
    }

    // Every token is enumerable, and most values aren't, so most never have their type looked up.
    private static Type? TokenTypeOf(object value) =>
        value is IEnumerable and not string ? TokenTypeByType.GetOrAdd(value.GetType(), static type => FindTokenType(type)) : null;

    private static Type? FindTokenType(Type type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.FullName == TokenTypeName)
                return current;
        }

        return null;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Only for a copy of Newtonsoft.Json merged into another assembly. If trimming removed the method, comparing two of its tokens throws.")]
    private static MethodInfo? FindDeepEquals(Type tokenType)
    {
        // The trimmer understands these constant names, and keeps the method. It couldn't follow the type of a value.
        var known = Type.GetType($"{TokenTypeName}, Newtonsoft.Json");
        return known == tokenType
            ? known.GetMethod(DeepEqualsName, BindingFlags.Public | BindingFlags.Static)
            : tokenType.GetMethod(DeepEqualsName, BindingFlags.Public | BindingFlags.Static);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Formats a JToken as compact JSON when ToString(Formatting, JsonConverter[]) is available; returns null otherwise.")]
    [UnconditionalSuppressMessage("Trimming", "IL2026",
        Justification = "Newtonsoft.Json is optional and discovered by reflection only when already loaded by the caller.")]
    [UnconditionalSuppressMessage("AOT", "IL3050",
        Justification = "Creating an empty JsonConverter[] for JToken.ToString is only invoked when Newtonsoft.Json is loaded.")]
    private static Func<object, string?>? FindFormatter(Type tokenType)
    {
        var assembly = tokenType.Assembly;
        var formattingType = assembly.GetType(FormattingTypeName);
        var converterType = assembly.GetType(ConverterTypeName);
        if (formattingType is null || converterType is null)
            return null;

        var toString = tokenType.GetMethod("ToString", BindingFlags.Public | BindingFlags.Instance, null, [formattingType, converterType.MakeArrayType()], null);
        if (toString is null)
            return null;

        var formattingNone = Enum.ToObject(formattingType, 0);
        var emptyConverters = Array.CreateInstance(converterType, 0);
        return token => InvokeToString(toString, token, formattingNone, emptyConverters);
    }

    private static string? InvokeToString(MethodInfo toString, object token, object formattingNone, Array emptyConverters)
    {
        try
        {
            return (string?)toString.Invoke(token, [formattingNone, emptyConverters]);
        }
        catch (TargetInvocationException)
        {
            return null;
        }
    }

    private static bool Invoke(MethodInfo deepEquals, object expected, object actual)
    {
        try
        {
            return (bool)deepEquals.Invoke(null, [expected, actual])!;
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            // A token can hold a value of the user's, which may throw. Surface that, as a direct call would.
            ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }
}
