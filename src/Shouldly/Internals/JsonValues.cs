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
/// Unlike an equality rule, this isn't registered: <c>System.Text.Json</c> is part of .NET, so Shouldly's
/// .NET build can refer to it without reflection. An equality rule registered for one of these types still decides
/// first. The netstandard2.0 build has a <c>JsonValues</c> of its own, which does the same by reflection.
/// </para>
/// <para>
/// A JSON value is atomic against non-JSON values everywhere: comparing a <see cref="JsonArray"/> or
/// <see cref="JsonObject"/> against a non-JSON collection (such as <c>List&lt;JsonNode?&gt;</c> or
/// <c>Dictionary&lt;string, JsonNode?&gt;</c>) never falls through to enumerating items, regardless of static type,
/// overload, or <c>ignoreOrder</c>. Both <see cref="Equality"/> and <c>ShouldBeEquivalentTo</c> treat a JSON value as
/// a single value, preserving transitivity (<c>JsonArray != JsonObject</c> even when both are empty).
/// </para>
/// </remarks>
static class JsonValues
{
    public static bool IsJsonType(Type type) =>
        type == typeof(JsonElement) || type == typeof(JsonDocument) || typeof(JsonNode).IsAssignableFrom(type);

    public static bool IsJsonObject(Type type) => typeof(JsonObject).IsAssignableFrom(type);

    public static bool IsJson(object value) =>
        value is JsonNode or JsonElement or JsonDocument;

    /// <summary>
    /// When both values are JSON, sets <paramref name="result"/> to whether they are the same JSON and returns
    /// <c>true</c>. Property order and insignificant whitespace don't count.
    /// </summary>
    public static bool TryEquals(object expected, object actual, out bool result)
    {
        if (!IsJson(expected) || !IsJson(actual))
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

    private const int MaxDifferences = 10;

    /// <summary>The JSON text of a JSON value, or null when <paramref name="value"/> isn't one.</summary>
    public static string? TextOf(object value) => value switch
    {
        JsonNode node => node.ToJsonString(),
        JsonDocument document => DocumentTextOf(document),
        JsonElement { ValueKind: JsonValueKind.Undefined } => "undefined",
        JsonElement element => element.GetRawText(),
        _ => null
    };

    /// <summary>
    /// Where two JSON values differ, reported by JSONPath (e.g. <c>$.items[2999].v should be 2 but was 1</c>),
    /// showing only the differing values at each path. Null when either isn't JSON, they are equal, or they
    /// differ only at the root (which the failure message's <c>should be</c> / <c>but was</c> lines already show).
    /// </summary>
    public static string? DescribeDifferences(object? expected, object? actual)
    {
        if (expected is null || actual is null)
            return null;

        expected = CapturedSequence.Original(expected);
        actual = CapturedSequence.Original(actual);
        if (!IsJson(expected) || !IsJson(actual))
            return null;

        try
        {
            expected = Unwrap(expected);
            actual = Unwrap(actual);
        }
        catch (ObjectDisposedException)
        {
            return null;
        }

        if (!HasValue(expected) || !HasValue(actual))
            return null;

        var lines = new List<string>();
        var truncated = false;
        var disposables = new List<IDisposable>();
        var work = new Stack<(string Path, object? Expected, object? Actual)>();
        work.Push(("$", expected, actual));

        try
        {
            while (work.Count > 0)
            {
                var (path, exp, act) = work.Pop();
                var expKind = KindOf(exp, disposables, out var expVal);
                var actKind = KindOf(act, disposables, out var actVal);

                if (expKind != actKind)
                {
                    if (path == "$")
                        return null;

                    if (!AddLine(lines, $"{path} should be {FormatValue(expVal)} but was {FormatValue(actVal)}", ref truncated))
                        break;

                    continue;
                }

                switch (expKind)
                {
                    case JsonValueKind.Object:
                        PushObjectChildren(path, expVal!, actVal!, work, lines, ref truncated);
                        if (truncated)
                            work.Clear();
                        break;

                    case JsonValueKind.Array:
                        PushArrayChildren(path, expVal!, actVal!, work, lines, ref truncated);
                        if (truncated)
                            work.Clear();
                        break;

                    case JsonValueKind.String:
                    case JsonValueKind.Number:
                        if (!SameLeaf(expVal!, actVal!))
                        {
                            if (FormatScalarMismatch(path, expVal!, actVal!) is { } line &&
                                !AddLine(lines, line, ref truncated))
                                work.Clear();
                        }
                        break;
                }
            }
        }
        finally
        {
            foreach (var disposable in disposables)
                disposable.Dispose();
        }

        if (lines.Count == 0)
            return null;

        if (truncated)
            lines.Add(StringHelpers.EnumerableTruncationMarker);

        return string.Join("\n", lines);
    }

    private static bool AddLine(List<string> lines, string line, ref bool truncated)
    {
        if (lines.Count == MaxDifferences)
        {
            truncated = true;
            return false;
        }

        lines.Add(line);
        return true;
    }

    private static JsonValueKind KindOf(object? value, List<IDisposable> disposables, out object? normalized)
    {
        normalized = value;
        if (value is null)
            return JsonValueKind.Null;

        if (value is JsonElement element)
            return element.ValueKind;

        if (value is JsonObject)
            return JsonValueKind.Object;

        if (value is JsonArray)
            return JsonValueKind.Array;

        if (value is JsonValue jsonValue)
        {
            var kind = jsonValue.GetValueKind();
            if (kind is JsonValueKind.Object or JsonValueKind.Array)
            {
                var document = JsonDocument.Parse(jsonValue.ToJsonString(), new JsonDocumentOptions { MaxDepth = int.MaxValue });
                disposables.Add(document);
                normalized = document.RootElement;
            }

            return kind;
        }

        return JsonValueKind.Undefined;
    }

    private static bool SameLeaf(object expected, object actual) =>
        (expected, actual) switch
        {
            (JsonElement expectedElement, JsonElement actualElement) => SameElement(expectedElement, actualElement),
            (JsonNode expectedNode, JsonNode actualNode) => JsonNode.DeepEquals(expectedNode, actualNode),
            (JsonNode expectedNode, JsonElement actualElement) => JsonNode.DeepEquals(expectedNode, JsonValue.Create(actualElement)),
            (JsonElement expectedElement, JsonNode actualNode) => JsonNode.DeepEquals(JsonValue.Create(expectedElement), actualNode),
            _ => false
        };

    private static void PushObjectChildren(
        string path,
        object expected,
        object actual,
        Stack<(string Path, object? Expected, object? Actual)> work,
        List<string> lines,
        ref bool truncated)
    {
        var actualMap = new Dictionary<string, Queue<object?>>(StringComparer.Ordinal);
        var actualOrder = new List<string>();
        foreach (var (name, value) in EnumerateObject(actual))
        {
            if (!actualMap.TryGetValue(name, out var queue))
            {
                actualMap[name] = queue = new();
                actualOrder.Add(name);
            }

            queue.Enqueue(value);
        }

        var children = new List<(string Path, object? Expected, object? Actual)>();
        foreach (var (name, expectedValue) in EnumerateObject(expected))
        {
            var childPath = AppendProperty(path, name);
            if (actualMap.TryGetValue(name, out var queue) && queue.Count > 0)
            {
                children.Add((childPath, expectedValue, queue.Dequeue()));
            }
            else if (!AddLine(lines, $"{childPath} is missing", ref truncated))
            {
                return;
            }
        }

        foreach (var name in actualOrder)
        {
            var queue = actualMap[name];
            while (queue.Count > 0)
            {
                queue.Dequeue();
                if (!AddLine(lines, $"{AppendProperty(path, name)} is not expected", ref truncated))
                    return;
            }
        }

        for (var i = children.Count - 1; i >= 0; i--)
            work.Push(children[i]);
    }

    private static void PushArrayChildren(
        string path,
        object expected,
        object actual,
        Stack<(string Path, object? Expected, object? Actual)> work,
        List<string> lines,
        ref bool truncated)
    {
        var expectedItems = EnumerateArray(expected);
        var actualItems = EnumerateArray(actual);
        var common = Math.Min(expectedItems.Count, actualItems.Count);

        for (var i = common; i < expectedItems.Count; i++)
        {
            if (!AddLine(lines, $"{path}[{i}] is missing", ref truncated))
                return;
        }

        for (var i = common; i < actualItems.Count; i++)
        {
            if (!AddLine(lines, $"{path}[{i}] is not expected", ref truncated))
                return;
        }

        for (var i = common - 1; i >= 0; i--)
            work.Push(($"{path}[{i}]", expectedItems[i], actualItems[i]));
    }

    private static IEnumerable<(string Name, object? Value)> EnumerateObject(object jsonObject)
    {
        if (jsonObject is JsonObject node)
        {
            foreach (var pair in node)
                yield return (pair.Key, pair.Value);
        }
        else if (jsonObject is JsonElement element)
        {
            foreach (var property in element.EnumerateObject())
                yield return (property.Name, property.Value);
        }
    }

    private static List<object?> EnumerateArray(object jsonArray)
    {
        if (jsonArray is JsonArray node)
        {
            var list = new List<object?>(node.Count);
            foreach (var item in node)
                list.Add(item);
            return list;
        }

        if (jsonArray is JsonElement element)
        {
            var list = new List<object?>(element.GetArrayLength());
            foreach (var item in element.EnumerateArray())
                list.Add(item);
            return list;
        }

        return [];
    }

    private static string FormatValue(object? value) =>
        value is null ? "null" : StringHelpers.ShortenText(TextOf(value) ?? "null");

    private static string? FormatScalarMismatch(string path, object expected, object actual)
    {
        var expText = TextOf(expected) ?? "null";
        var actText = TextOf(actual) ?? "null";
        var limit = ShouldlyConfiguration.MaxStringLengthInMessages;

        if (expText.Length <= limit && actText.Length <= limit)
            return path == "$" ? null : $"{path} should be {expText} but was {actText}";

        var diffIndex = 0;
        var minLen = Math.Min(expText.Length, actText.Length);
        while (diffIndex < minLen && expText[diffIndex] == actText[diffIndex])
            diffIndex++;

        return $"{path} differs at character {diffIndex}: expected {ExcerptAround(expText, diffIndex)} but was {ExcerptAround(actText, diffIndex)}";
    }

    private static string ExcerptAround(string text, int index)
    {
        const int contextBefore = 20;
        const int contextAfter = 40;
        var start = Math.Max(0, index - contextBefore);
        var end = Math.Min(text.Length, index + contextAfter);
        var prefix = start > 0 ? "..." : "";
        var suffix = end < text.Length ? "..." : "";
        return prefix + text[start..end] + suffix;
    }

    private static string AppendProperty(string path, string name) =>
        IsSimpleIdentifier(name)
            ? $"{path}.{name}"
            : $"{path}[\"{JsonEncodedText.Encode(name)}\"]";

    private static bool IsSimpleIdentifier(string name)
    {
        if (name.Length == 0 || !(char.IsLetter(name[0]) || name[0] == '_'))
            return false;

        for (var i = 1; i < name.Length; i++)
        {
            var c = name[i];
            if (!(char.IsLetterOrDigit(c) || c == '_'))
                return false;
        }

        return true;
    }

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

    // Walks objects and arrays as JsonElement.DeepEquals does, which the tests hold it to. A string or a number is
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
