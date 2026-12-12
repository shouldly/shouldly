#if NET8_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Shouldly.Internals;

/// <summary>
/// The JSON values of <c>System.Text.Json</c>: a <see cref="JsonNode"/>, a <see cref="JsonElement"/> or a
/// <see cref="JsonDocument"/>. None defines equality, and none can be compared as anything else it looks like. A
/// <see cref="JsonObject"/> is a dictionary of values that compare by reference, an empty <see cref="JsonArray"/> has
/// the same items as an empty <see cref="JsonObject"/>, a <see cref="JsonElement"/> shows only the kind of value it
/// is among its members, and a <see cref="JsonDocument"/> compares by reference. So <see cref="Equality"/> and
/// <c>ShouldBeEquivalentTo</c> compare two of them as JSON, whole, and a failure message shows them as JSON.
/// </summary>
/// <remarks>
/// <para>
/// Unlike an equality rule, this isn't registered: <c>System.Text.Json</c> is part of .NET from .NET 8, where
/// Shouldly can refer to it without reflection. An equality rule registered for one of these types still decides
/// first. On older frameworks Shouldly doesn't know the types, and their users register the rule.
/// </para>
/// <para>
/// A JSON value is strictly atomic against non-JSON values: comparing a <see cref="JsonArray"/> or
/// <see cref="JsonObject"/> against a non-JSON collection (such as <c>List&lt;JsonNode&gt;</c> or
/// <c>Dictionary&lt;string, int&gt;</c>) never falls through to enumerating items. Both <see cref="Equality"/> and
/// <c>ShouldBeEquivalentTo</c> treat a JSON value as a single value, preserving transitivity
/// (<c>JsonArray != JsonObject</c> even when both are empty).
/// </para>
/// </remarks>
static class JsonValues
{
    public static bool IsJsonType(Type type) =>
        type == typeof(JsonElement) || type == typeof(JsonDocument) || typeof(JsonNode).IsAssignableFrom(type);

    public static bool IsJson(object value) =>
        value is JsonNode or JsonElement;

    /// <summary>
    /// When both values are JSON, sets <paramref name="result"/> to whether they are the same JSON and returns
    /// <c>true</c>. Property order and insignificant whitespace don't count.
    /// </summary>
    public static bool TryEquals(object expected, object actual, out bool result)
    {
        if (!IsJsonValue(expected) || !IsJsonValue(actual))
        {
            result = false;
            return false;
        }

        expected = Unwrap(expected);
        actual = Unwrap(actual);

        // A default JsonElement holds no JSON, so it equals only another.
        var expectedHasValue = HasValue(expected);
        result = expectedHasValue == HasValue(actual) && (!expectedHasValue || SameJson(expected, actual));
        return true;
    }

    /// <summary>The JSON text of a JSON value, or null when <paramref name="value"/> isn't one.</summary>
    public static string? TextOf(object value) => value switch
    {
        JsonNode node => node.ToJsonString(),
        JsonDocument document => DocumentTextOf(document),
        JsonElement { ValueKind: JsonValueKind.Undefined } => "undefined",
        JsonElement element => element.GetRawText(),
        _ => null
    };

    private static bool IsJsonValue(object value) =>
        value is JsonNode or JsonElement or JsonDocument;

    private static object Unwrap(object json) =>
        json is JsonDocument document ? document.RootElement : json;

    private static string? DocumentTextOf(JsonDocument document)
    {
        try
        {
            return TextOf(document.RootElement);
        }
        catch (ObjectDisposedException)
        {
            return null;
        }
    }

    // Two elements are compared directly, two nodes via JsonNode.DeepEquals, and a node against an element by
    // walking both structurally (converting an element with duplicate property names into a JsonObject throws).
    private static bool SameJson(object expected, object actual) =>
        (expected, actual) switch
        {
            (JsonElement expectedElement, JsonElement actualElement) => SameElement(expectedElement, actualElement),
            (JsonNode expectedNode, JsonNode actualNode) => JsonNode.DeepEquals(expectedNode, actualNode),
            (JsonNode expectedNode, JsonElement actualElement) => SameNodeAndElement(expectedNode, actualElement),
            (JsonElement expectedElement, JsonNode actualNode) => SameNodeAndElement(actualNode, expectedElement),
            _ => false
        };

    // Walks a JsonNode against a JsonElement without converting the element into a JsonObject/JsonArray: a
    // JsonElement may contain duplicate property names (which makes JsonObject.Create throw ArgumentException),
    // and JSON null inside a JsonObject or JsonArray is represented as a null JsonNode reference.
    private static bool SameNodeAndElement(JsonNode? node, JsonElement element)
    {
        if (node is null)
            return element.ValueKind == JsonValueKind.Null;

        return element.ValueKind switch
        {
            JsonValueKind.Object => node is JsonObject jsonObject ? SameObject(jsonObject, element) : SameWrappedValue(node, element),
            JsonValueKind.Array => node is JsonArray jsonArray ? SameArray(jsonArray, element) : SameWrappedValue(node, element),
            JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False =>
                node is JsonValue && JsonNode.DeepEquals(node, JsonValue.Create(element)),
            _ => false
        };
    }

    // A JsonValue can wrap a .NET array or object, such as JsonValue.Create(new[] { 1 }), which is the JSON [1] but
    // no JsonArray. It is read as the JSON it writes, which may nest deeper than a parser allows by default: a wrapped
    // JsonElement is written whole, however deep whatever read it allowed it to be.
    private static bool SameWrappedValue(JsonNode node, JsonElement element)
    {
        if (node is not JsonValue)
            return false;

        using var document = JsonDocument.Parse(node.ToJsonString(), new JsonDocumentOptions { MaxDepth = int.MaxValue });
        return SameElement(document.RootElement, element);
    }

    private static bool SameObject(JsonObject node, JsonElement element)
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();

        // JsonObject has unique property names; if element repeats any property name it can never match.
        var ordinalLookup = node.Options?.PropertyNameCaseInsensitive == true
            ? node.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal)
            : null;

        var matched = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!matched.Add(property.Name))
                return false;

            var found = ordinalLookup is not null
                ? ordinalLookup.TryGetValue(property.Name, out var nodeValue)
                : node.TryGetPropertyValue(property.Name, out nodeValue);
            if (!found || !SameNodeAndElement(nodeValue, property.Value))
                return false;
        }

        return matched.Count == node.Count;
    }

    private static bool SameArray(JsonArray node, JsonElement element)
    {
        if (node.Count != element.GetArrayLength())
            return false;

        RuntimeHelpers.EnsureSufficientExecutionStack();

        var index = 0;
        foreach (var item in element.EnumerateArray())
        {
            if (!SameNodeAndElement(node[index++], item))
                return false;
        }

        return true;
    }

    // JsonElement.DeepEquals does this from .NET 9. Shouldly also runs on .NET 8, so it walks objects and arrays
    // itself wherever it runs, and what it does is then the same, and tested, on each. A string or a number is still
    // compared by the runtime.
    private static bool SameElement(JsonElement expected, JsonElement actual)
    {
        if (expected.ValueKind != actual.ValueKind)
            return false;

        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                RuntimeHelpers.EnsureSufficientExecutionStack();
                return SameProperties(expected, actual);

            case JsonValueKind.Array:
                RuntimeHelpers.EnsureSufficientExecutionStack();
                return SameItems(expected, actual);

            case JsonValueKind.String:
            case JsonValueKind.Number:
                return JsonNode.DeepEquals(JsonValue.Create(expected), JsonValue.Create(actual));

            default:
                // true, false and null are each the only value of their kind.
                return true;
        }
    }

    private static bool SameItems(JsonElement expected, JsonElement actual)
    {
        if (expected.GetArrayLength() != actual.GetArrayLength())
            return false;

        using var expectedItems = expected.EnumerateArray();
        using var actualItems = actual.EnumerateArray();
        while (expectedItems.MoveNext() && actualItems.MoveNext())
        {
            if (!SameElement(expectedItems.Current, actualItems.Current))
                return false;
        }

        return true;
    }

    // Properties are matched by name, in any order. Those that share a name are matched in the order they come in.
    private static bool SameProperties(JsonElement expected, JsonElement actual)
    {
        var actualValues = new Dictionary<string, Queue<JsonElement>>(StringComparer.Ordinal);
        var unmatched = 0;
        foreach (var property in actual.EnumerateObject())
        {
            if (!actualValues.TryGetValue(property.Name, out var values))
                actualValues[property.Name] = values = new();

            values.Enqueue(property.Value);
            unmatched++;
        }

        foreach (var property in expected.EnumerateObject())
        {
            if (!actualValues.TryGetValue(property.Name, out var values) ||
                values.Count == 0 ||
                !SameElement(property.Value, values.Dequeue()))
                return false;

            unmatched--;
        }

        return unmatched == 0;
    }

    private static bool HasValue(object json) =>
        json is not JsonElement { ValueKind: JsonValueKind.Undefined };
}
#endif
