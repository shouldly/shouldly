#if !NET8_0_OR_GREATER
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace Shouldly.Internals;

/// <summary>
/// The JSON values of <c>System.Text.Json</c>: a <c>JsonNode</c>, a <c>JsonElement</c> or a
/// <c>JsonDocument</c>. The netstandard2.0 build can't refer to those types, so it recognises them by name
/// and compares two of them as JSON through reflection, matching the .NET build.
/// </summary>
/// <remarks>
/// A JSON value is atomic against non-JSON values: a <c>JsonArray</c> or <c>JsonObject</c> is never walked
/// as a collection against a list or dictionary of another kind. An equality rule registered for one of
/// these types still decides first.
/// </remarks>
static class JsonValues
{
    private const string JsonElementName = "System.Text.Json.JsonElement";
    private const string JsonDocumentName = "System.Text.Json.JsonDocument";
    private const string JsonNodeName = "System.Text.Json.Nodes.JsonNode";
    private const string JsonObjectName = "System.Text.Json.Nodes.JsonObject";
    private const string JsonArrayName = "System.Text.Json.Nodes.JsonArray";
    private const string JsonValueName = "System.Text.Json.Nodes.JsonValue";

    private static readonly ConcurrentDictionary<Assembly, StjApi?> ApiByAssembly = new();

    public static bool IsJsonType(Type type)
    {
        if (type.FullName is JsonElementName or JsonDocumentName)
            return true;

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.FullName == JsonNodeName)
                return true;
        }

        return false;
    }

    public static bool IsJson(object value) => IsJsonType(value.GetType());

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

        var api = ApiOf(expected) ?? ApiOf(actual);
        if (api is null)
        {
            result = false;
            return true;
        }

        expected = Unwrap(api, expected);
        actual = Unwrap(api, actual);

        var expectedHasValue = HasValue(api, expected);
        result = expectedHasValue == HasValue(api, actual) && (!expectedHasValue || SameJson(api, expected, actual));
        return true;
    }

    /// <summary>The JSON text of a JSON value, or null when <paramref name="value"/> isn't one.</summary>
    public static string? TextOf(object value)
    {
        if (!IsJson(value))
            return null;

        var api = ApiOf(value);
        if (api is null)
            return null;

        if (IsJsonDocument(value))
            return DocumentTextOf(api, value);

        if (IsJsonElement(value))
            return ElementTextOf(api, value);

        return Invoke<string>(api.NodeToJsonString, value, [null]);
    }

    private static StjApi? ApiOf(object value) =>
        ApiByAssembly.GetOrAdd(value.GetType().Assembly, static assembly => StjApi.TryLoad(assembly));

    private static object Unwrap(StjApi api, object json) =>
        IsJsonDocument(json) ? Get(api.DocumentRootElement, json)! : json;

    private static string? DocumentTextOf(StjApi api, object document)
    {
        try
        {
            return TextOf(Unwrap(api, document));
        }
        catch (TargetInvocationException e) when (e.InnerException is ObjectDisposedException)
        {
            return null;
        }
        catch (ObjectDisposedException)
        {
            return null;
        }
    }

    private static string ElementTextOf(StjApi api, object element) =>
        KindOf(api, element) == "Undefined" ? "undefined" : Invoke<string>(api.ElementGetRawText, element)!;

    private static bool SameJson(StjApi api, object expected, object actual)
    {
        var expectedIsElement = IsJsonElement(expected);
        var actualIsElement = IsJsonElement(actual);
        var expectedIsNode = IsJsonNode(expected);
        var actualIsNode = IsJsonNode(actual);

        if (expectedIsElement && actualIsElement)
            return SameElement(api, expected, actual);
        if (expectedIsNode && actualIsNode)
            return Invoke<bool>(api.NodeDeepEquals, null, expected, actual);
        if (expectedIsNode && actualIsElement)
            return SameNodeAndElement(api, expected, actual);
        if (expectedIsElement && actualIsNode)
            return SameNodeAndElement(api, actual, expected);
        return false;
    }

    private static bool SameNodeAndElement(StjApi api, object? node, object element)
    {
        if (node is null)
            return KindOf(api, element) == "Null";

        return KindOf(api, element) switch
        {
            "Object" => IsJsonObject(node) ? SameObject(api, node, element) : SameWrappedValue(api, node, element),
            "Array" => IsJsonArray(node) ? SameArray(api, node, element) : SameWrappedValue(api, node, element),
            "String" or "Number" or "True" or "False" =>
                IsJsonValue(node) && Invoke<bool>(api.NodeDeepEquals, null, node, CreateValueFromElement(api, element)),
            _ => false
        };
    }

    private static bool SameWrappedValue(StjApi api, object node, object element)
    {
        if (!IsJsonValue(node))
            return false;

        var json = Invoke<string>(api.NodeToJsonString, node, [null])!;
        var document = ParseDocument(api, json);
        try
        {
            return SameElement(api, Get(api.DocumentRootElement, document)!, element);
        }
        finally
        {
            (document as IDisposable)?.Dispose();
        }
    }

    private static bool SameObject(StjApi api, object node, object element)
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();

        var caseInsensitive = NodeOptionsCaseInsensitive(api, node);
        Dictionary<string, object?>? ordinalLookup = null;
        if (caseInsensitive)
        {
            ordinalLookup = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var pair in EnumerateObjectNode(api, node))
                ordinalLookup[pair.Key] = pair.Value;
        }

        var matched = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in EnumerateElementObject(api, element))
        {
            if (!matched.Add(property.Name))
                return false;

            object? nodeValue;
            bool found;
            if (ordinalLookup is not null)
                found = ordinalLookup.TryGetValue(property.Name, out nodeValue);
            else
                found = TryGetPropertyValue(api, node, property.Name, out nodeValue);

            if (!found || !SameNodeAndElement(api, nodeValue, property.Value))
                return false;
        }

        return matched.Count == Invoke<int>(api.ObjectCount, node);
    }

    private static bool SameArray(StjApi api, object node, object element)
    {
        var nodeCount = Invoke<int>(api.ArrayCount, node);
        if (nodeCount != Invoke<int>(api.ElementGetArrayLength, element))
            return false;

        RuntimeHelpers.EnsureSufficientExecutionStack();

        var index = 0;
        foreach (var item in EnumerateElementArray(api, element))
        {
            var nodeItem = Invoke(api.ArrayGetItem, node, index++);
            if (!SameNodeAndElement(api, nodeItem, item))
                return false;
        }

        return true;
    }

    private static bool SameElement(StjApi api, object expected, object actual)
    {
        var expectedKind = KindOf(api, expected);
        if (expectedKind != KindOf(api, actual))
            return false;

        switch (expectedKind)
        {
            case "Object":
                RuntimeHelpers.EnsureSufficientExecutionStack();
                return SameProperties(api, expected, actual);

            case "Array":
                RuntimeHelpers.EnsureSufficientExecutionStack();
                return SameItems(api, expected, actual);

            case "String":
            case "Number":
                return Invoke<bool>(api.NodeDeepEquals, null, CreateValueFromElement(api, expected), CreateValueFromElement(api, actual));

            default:
                return true;
        }
    }

    private static bool SameItems(StjApi api, object expected, object actual)
    {
        if (Invoke<int>(api.ElementGetArrayLength, expected) != Invoke<int>(api.ElementGetArrayLength, actual))
            return false;

        using var expectedItems = EnumerateElementArray(api, expected).GetEnumerator();
        using var actualItems = EnumerateElementArray(api, actual).GetEnumerator();
        while (expectedItems.MoveNext() && actualItems.MoveNext())
        {
            if (!SameElement(api, expectedItems.Current, actualItems.Current))
                return false;
        }

        return true;
    }

    private static bool SameProperties(StjApi api, object expected, object actual)
    {
        var actualValues = new Dictionary<string, Queue<object>>(StringComparer.Ordinal);
        var unmatched = 0;
        foreach (var property in EnumerateElementObject(api, actual))
        {
            if (!actualValues.TryGetValue(property.Name, out var values))
                actualValues[property.Name] = values = new Queue<object>();

            values.Enqueue(property.Value);
            unmatched++;
        }

        foreach (var property in EnumerateElementObject(api, expected))
        {
            if (!actualValues.TryGetValue(property.Name, out var values) ||
                values.Count == 0 ||
                !SameElement(api, property.Value, values.Dequeue()))
                return false;

            unmatched--;
        }

        return unmatched == 0;
    }

    private static bool HasValue(StjApi api, object json) =>
        !IsJsonElement(json) || KindOf(api, json) != "Undefined";

    private static bool IsJsonElement(object value) => value.GetType().FullName == JsonElementName;

    private static bool IsJsonDocument(object value) => value.GetType().FullName == JsonDocumentName;

    private static bool IsJsonNode(object value) => IsNamedOrDerived(value.GetType(), JsonNodeName);

    private static bool IsJsonObject(object value) => IsNamedOrDerived(value.GetType(), JsonObjectName);

    private static bool IsJsonArray(object value) => IsNamedOrDerived(value.GetType(), JsonArrayName);

    private static bool IsJsonValue(object value) => IsNamedOrDerived(value.GetType(), JsonValueName);

    private static bool IsNamedOrDerived(Type type, string fullName)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.FullName == fullName)
                return true;
        }

        return false;
    }

    private static string KindOf(StjApi api, object element) =>
        Get(api.ElementValueKind, element)!.ToString()!;

    private static object? CreateValueFromElement(StjApi api, object element) =>
        api.JsonValueCreateFromElement.GetParameters().Length == 1
            ? Invoke(api.JsonValueCreateFromElement, null, element)
            : Invoke(api.JsonValueCreateFromElement, null, element, null);

    private static object ParseDocument(StjApi api, string json)
    {
        var options = Activator.CreateInstance(api.DocumentOptionsType)!;
        Set(api.DocumentOptionsMaxDepth, options, int.MaxValue);
        return Invoke(api.DocumentParse, null, json, options)!;
    }

    private static bool NodeOptionsCaseInsensitive(StjApi api, object node)
    {
        var options = Get(api.NodeOptions, node);
        return options is not null && Get(api.NodeOptionsCaseInsensitive, options) is true;
    }

    private static bool TryGetPropertyValue(StjApi api, object node, string name, out object? value)
    {
        var args = new object?[] { name, null };
        var found = Invoke<bool>(api.ObjectTryGetPropertyValue, node, args);
        value = args[1];
        return found;
    }

    private static IEnumerable<KeyValuePair<string, object?>> EnumerateObjectNode(StjApi api, object node)
    {
        foreach (var item in (IEnumerable)node)
        {
            var type = item!.GetType();
            yield return new(
                (string)type.GetProperty("Key")!.GetValue(item)!,
                type.GetProperty("Value")!.GetValue(item));
        }
    }

    private static IEnumerable<(string Name, object Value)> EnumerateElementObject(StjApi api, object element)
    {
        var enumerator = Invoke(api.ElementEnumerateObject, element)!;
        foreach (var property in EnumerateStructEnumerator(enumerator))
        {
            var type = property.GetType();
            yield return (
                (string)type.GetProperty("Name")!.GetValue(property)!,
                type.GetProperty("Value")!.GetValue(property)!);
        }
    }

    private static IEnumerable<object> EnumerateElementArray(StjApi api, object element)
    {
        var enumerator = Invoke(api.ElementEnumerateArray, element)!;
        foreach (var item in EnumerateStructEnumerator(enumerator))
            yield return item;
    }

    private static IEnumerable<object> EnumerateStructEnumerator(object enumerator)
    {
        var type = enumerator.GetType();
        var moveNext = type.GetMethod("MoveNext", Type.EmptyTypes)!;
        var current = type.GetProperty("Current")!;
        while ((bool)moveNext.Invoke(enumerator, null)!)
            yield return current.GetValue(enumerator)!;
    }

    private static object? Get(PropertyInfo property, object target) => property.GetValue(target);

    private static void Set(PropertyInfo property, object target, object value) => property.SetValue(target, value);

    private static object? Invoke(MethodInfo method, object? target, params object?[] args) =>
        InvokeCore(method, target, args);

    private static T Invoke<T>(MethodInfo method, object? target, params object?[] args) =>
        (T)InvokeCore(method, target, args)!;

    private static object? InvokeCore(MethodInfo method, object? target, object?[] args)
    {
        try
        {
            return method.Invoke(target, args);
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }

    private sealed class StjApi
    {
        public required Type DocumentOptionsType { get; init; }
        public required PropertyInfo DocumentRootElement { get; init; }
        public required PropertyInfo DocumentOptionsMaxDepth { get; init; }
        public required MethodInfo DocumentParse { get; init; }
        public required PropertyInfo ElementValueKind { get; init; }
        public required MethodInfo ElementGetRawText { get; init; }
        public required MethodInfo ElementGetArrayLength { get; init; }
        public required MethodInfo ElementEnumerateObject { get; init; }
        public required MethodInfo ElementEnumerateArray { get; init; }
        public required MethodInfo NodeToJsonString { get; init; }
        public required MethodInfo NodeDeepEquals { get; init; }
        public required PropertyInfo NodeOptions { get; init; }
        public required PropertyInfo NodeOptionsCaseInsensitive { get; init; }
        public required MethodInfo ObjectCount { get; init; }
        public required MethodInfo ObjectTryGetPropertyValue { get; init; }
        public required MethodInfo ArrayCount { get; init; }
        public required MethodInfo ArrayGetItem { get; init; }
        public required MethodInfo JsonValueCreateFromElement { get; init; }

        public static StjApi? TryLoad(Assembly assembly)
        {
            var element = assembly.GetType(JsonElementName) ?? assembly.GetType(JsonDocumentName) ?? FindNodeAssembly(assembly);
            if (element is null)
                return null;

            var jsonAssembly = element.Assembly;
            var elementType = jsonAssembly.GetType(JsonElementName);
            var documentType = jsonAssembly.GetType(JsonDocumentName);
            var nodeType = jsonAssembly.GetType(JsonNodeName);
            var objectType = jsonAssembly.GetType(JsonObjectName);
            var arrayType = jsonAssembly.GetType(JsonArrayName);
            var valueType = jsonAssembly.GetType(JsonValueName);
            var documentOptionsType = jsonAssembly.GetType("System.Text.Json.JsonDocumentOptions");
            var nodeOptionsType = jsonAssembly.GetType("System.Text.Json.Nodes.JsonNodeOptions");
            if (elementType is null || documentType is null || nodeType is null || objectType is null ||
                arrayType is null || valueType is null || documentOptionsType is null || nodeOptionsType is null)
                return null;

            var createFromElement = valueType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(method =>
                    method.Name == "Create" &&
                    !method.IsGenericMethod &&
                    method.GetParameters() is [{ ParameterType: var parameterType }, ..] &&
                    parameterType == elementType);

            if (createFromElement is null)
                return null;

            return new StjApi
            {
                DocumentOptionsType = documentOptionsType,
                DocumentRootElement = documentType.GetProperty("RootElement")!,
                DocumentOptionsMaxDepth = documentOptionsType.GetProperty("MaxDepth")!,
                DocumentParse = documentType.GetMethod("Parse", [typeof(string), documentOptionsType])!,
                ElementValueKind = elementType.GetProperty("ValueKind")!,
                ElementGetRawText = elementType.GetMethod("GetRawText", Type.EmptyTypes)!,
                ElementGetArrayLength = elementType.GetMethod("GetArrayLength", Type.EmptyTypes)!,
                ElementEnumerateObject = elementType.GetMethod("EnumerateObject", Type.EmptyTypes)!,
                ElementEnumerateArray = elementType.GetMethod("EnumerateArray", Type.EmptyTypes)!,
                NodeToJsonString = nodeType.GetMethod("ToJsonString", [jsonAssembly.GetType("System.Text.Json.JsonSerializerOptions")!])
                    ?? nodeType.GetMethods().First(method => method.Name == "ToJsonString" && method.GetParameters().Length == 1),
                NodeDeepEquals = nodeType.GetMethod("DeepEquals", [nodeType, nodeType])!,
                NodeOptions = nodeType.GetProperty("Options")!,
                NodeOptionsCaseInsensitive = nodeOptionsType.GetProperty("PropertyNameCaseInsensitive")!,
                ObjectCount = objectType.GetProperty("Count")!.GetGetMethod()!,
                ObjectTryGetPropertyValue = objectType.GetMethod("TryGetPropertyValue", [typeof(string), nodeType.MakeByRefType()])!,
                ArrayCount = arrayType.GetProperty("Count")!.GetGetMethod()!,
                ArrayGetItem = arrayType.GetMethod("get_Item", [typeof(int)])!,
                JsonValueCreateFromElement = createFromElement
            };
        }

        private static Type? FindNodeAssembly(Assembly assembly) =>
            assembly.GetType(JsonNodeName) ?? assembly.GetType(JsonObjectName) ?? assembly.GetType(JsonArrayName) ?? assembly.GetType(JsonValueName);
    }
}
#endif
