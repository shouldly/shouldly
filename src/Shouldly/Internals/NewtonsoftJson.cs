using System.Collections.Concurrent;

namespace Shouldly.Internals;

/// <summary>
/// The JSON values of Newtonsoft.Json: a <c>JToken</c>, and so a <c>JObject</c>, <c>JArray</c>, <c>JValue</c> or
/// <c>JProperty</c>. A token is an enumerable of its children, of which a single value has none, so walked as sequences
/// any two single values are equal (issue #1533). So <see cref="Equality"/> and <c>ShouldBeEquivalentTo</c> compare two
/// of them whole, by Newtonsoft.Json's own <c>JToken.DeepEquals</c>, and a failure message shows them as JSON.
/// </summary>
/// <remarks>
/// <para>
/// Shouldly doesn't reference Newtonsoft.Json, so it recognizes a token by the name of its type and calls it by
/// reflection. An equality rule registered for one of these types still decides first.
/// </para>
/// <para>
/// Unlike a <c>System.Text.Json</c> value (see <c>JsonValues</c>), a <c>JArray</c> or a <c>JObject</c> can still be
/// compared with a collection that isn't JSON, item by item: it is an <c>IEnumerable&lt;JToken&gt;</c>, and is
/// passed as one. Any other token is a single value, and never equals a collection.
/// </para>
/// </remarks>
static class NewtonsoftJson
{
    private const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static;
    private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;

    private static readonly ConcurrentDictionary<Type, TokenType?> TokenTypes = new();

    private enum Kind
    {
        Value,
        Array,
        Object
    }

    /// <summary>
    /// When both values are tokens, sets <paramref name="result"/> to whether they are the same JSON, as
    /// <c>JToken.DeepEquals</c> judges it, and returns <c>true</c>.
    /// </summary>
    public static bool TryEquals(object expected, object actual, out bool result)
    {
        result = false;
        if (Find(expected) is not { } expectedType || Find(actual) is not { } actualType)
            return false;

        // Two copies of Newtonsoft.Json, such as one merged into another library, have a JToken each.
        if (expectedType.Token != actualType.Token)
            return true;

        // Walking them instead would pass whatever they hold.
        if (expectedType.DeepEquals is not { } deepEquals)
            throw new NotSupportedException(
                "Shouldly compares Newtonsoft.Json tokens with JToken.DeepEquals, and can't find it, which trimming can cause. " +
                "Register it before any test runs: ShouldlyConfiguration.UseEquality<JToken>(JToken.DeepEquals);");

        result = (bool)deepEquals.Invoke(null, [expected, actual])!;
        return true;
    }

    /// <summary>The JSON text of a token, or null when <paramref name="value"/> isn't one, or can't be written.</summary>
    public static string? TextOf(object value)
    {
        if (Find(value)?.WriteText is not { } writeText)
            return null;

        try
        {
            // Reflection passes a null Formatting as its default, None, which writes a single line.
            return (string?)writeText.Invoke(value, [null, null]);
        }
        catch (TargetInvocationException)
        {
            return null;
        }
    }

    /// <summary>Whether a type is a token other than a <c>JArray</c> or a <c>JObject</c>, which are collections.</summary>
    public static bool IsSingleValueType(Type type) => Find(type) is { Kind: Kind.Value };

    /// <summary>
    /// Whether the two can't be compared item by item: either is a token holding a single value, which enumerates as
    /// empty, or one is a <c>JArray</c> and the other a <c>JObject</c>.
    /// </summary>
    public static bool AreNeverWalked(object expected, object actual)
    {
        var expectedKind = Find(expected)?.Kind;
        var actualKind = Find(actual)?.Kind;
        return expectedKind == Kind.Value ||
               actualKind == Kind.Value ||
               (expectedKind is not null && actualKind is not null && expectedKind != actualKind);
    }

    /// <summary>Whether both are a <c>JObject</c>, whose properties are in no order.</summary>
    public static bool AreObjects(object expected, object actual) =>
        Find(expected) is { Kind: Kind.Object } && Find(actual) is { Kind: Kind.Object };

    // A token is enumerable, which spares any other value the lookup.
    private static TokenType? Find(object value) =>
        value is IEnumerable and not string ? Find(value.GetType()) : null;

    private static TokenType? Find(Type type) =>
        typeof(IEnumerable).IsAssignableFrom(type) ? TokenTypes.GetOrAdd(type, static t => Read(t)) : null;

    private static TokenType? Read(Type type)
    {
        var kind = Kind.Value;
        for (var current = type; current is not null; current = current.BaseType)
        {
            switch (current.FullName)
            {
                case "Newtonsoft.Json.Linq.JArray":
                    kind = Kind.Array;
                    break;
                case "Newtonsoft.Json.Linq.JObject":
                    kind = Kind.Object;
                    break;
                case "Newtonsoft.Json.Linq.JToken":
                    return new(current, kind, FindDeepEquals(current), FindWriteText(current));
            }
        }

        return null;
    }

    // Trimming keeps a method that nothing calls only when it is looked up by name on a type that is itself named in
    // full, which is what the second half of each of these two is for.
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = NamedInFull)]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = NamedInFull)]
    private static MethodInfo? FindDeepEquals(Type token) =>
        token.GetMethod("DeepEquals", PublicStatic) ??
        Type.GetType("Newtonsoft.Json.Linq.JToken, Newtonsoft.Json")?.GetMethod("DeepEquals", PublicStatic);

    // JToken.ToString(Formatting, params JsonConverter[]).
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = NamedInFull)]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = NamedInFull)]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = WritesNoOtherObject)]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = WritesNoOtherObject)]
    private static MethodInfo? FindWriteText(Type token) =>
        Array.Find(token.GetMethods(PublicInstance), method => method.Name == "ToString" && method.GetParameters().Length == 2) ??
        (Type.GetType("Newtonsoft.Json.Formatting, Newtonsoft.Json") is { } formatting &&
         Type.GetType("Newtonsoft.Json.JsonConverter[], Newtonsoft.Json") is { } converters
            ? Type.GetType("Newtonsoft.Json.Linq.JToken, Newtonsoft.Json")?.GetMethod("ToString", PublicInstance, null, [formatting, converters], null)
            : null);

    private const string NamedInFull =
        "The methods are also looked up on JToken by its full name, which keeps them. If one is missing all the same, comparing two tokens throws rather than passing, and a message shows them as the collections they are.";

    private const string WritesNoOtherObject =
        "Only a JsonConverter could make a token serialize an object by reflection, and none is passed. JToken.ToString() suppresses the same warnings.";

    private sealed record TokenType(Type Token, Kind Kind, MethodInfo? DeepEquals, MethodInfo? WriteText);
}
