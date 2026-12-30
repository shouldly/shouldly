#if !NET8_0_OR_GREATER
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;

namespace Shouldly.Internals;

/// <summary>
/// What the .NET build's <c>JsonValues</c> does, for the netstandard2.0 build, which doesn't reference
/// <c>System.Text.Json</c>. It recognizes the types by name, and calls the library's own <c>DeepEquals</c> by reflection,
/// as <see cref="NewtonsoftJson"/> does. An equality rule registered for one of the types decides first.
/// </summary>
static class JsonValues
{
    private const string Namespace = "System.Text.Json.";
    private const string NodeName = Namespace + "Nodes.JsonNode";
    private const string ObjectName = Namespace + "Nodes.JsonObject";
    private const string ArrayName = Namespace + "Nodes.JsonArray";
    private const string ElementName = Namespace + "JsonElement";
    private const string DocumentName = Namespace + "JsonDocument";

    private static readonly ConcurrentDictionary<Type, Kind> KindByType = new();
    private static readonly ConcurrentDictionary<Assembly, Library> LibraryByAssembly = new();

    private enum Kind
    {
        NotJson,
        Node,
        Element,
        Document
    }

    public static bool IsJsonType(Type type) => KindOf(type) != Kind.NotJson;

    public static bool IsJsonObject(Type type) => type.FullName == ObjectName;

    public static bool IsJson(object value) => IsJsonType(value.GetType());

    /// <summary>
    /// When both values are JSON, sets <paramref name="result"/> to whether they are the same JSON and returns
    /// <c>true</c>. Property order and insignificant whitespace don't count.
    /// </summary>
    /// <exception cref="NotSupportedException">The version of <c>System.Text.Json</c> in use can't compare JSON.</exception>
    public static bool TryEquals(object expected, object actual, out bool result)
    {
        result = false;
        if (!IsJson(expected) || !IsJson(actual))
            return false;

        // Of two copies of the library, neither can compare the other's values.
        var library = LibraryOf(expected);
        if (library == LibraryOf(actual))
            result = library.SameJson(library.Unwrap(expected), library.Unwrap(actual));

        return true;
    }

    /// <summary>The JSON text of a JSON value, or null when <paramref name="value"/> isn't one.</summary>
    public static string? TextOf(object value)
    {
        if (!IsJson(value))
            return null;

        try
        {
            var library = LibraryOf(value);
            return library.TextOf(library.Unwrap(value));
        }
        catch (ObjectDisposedException) when (KindOf(value.GetType()) == Kind.Document)
        {
            return null;
        }
    }

    private static Kind KindOf(Type type) =>
        KindByType.GetOrAdd(type, static type =>
        {
            for (var current = type; current is not null; current = current.BaseType)
            {
                switch (current.FullName)
                {
                    case NodeName: return Kind.Node;
                    case ElementName: return Kind.Element;
                    case DocumentName: return Kind.Document;
                }
            }

            return Kind.NotJson;
        });

    // The types that derive from JsonNode are all in the assembly it is in.
    private static Library LibraryOf(object json) =>
        LibraryByAssembly.GetOrAdd(json.GetType().Assembly, static assembly => new(assembly));

    /// <summary>The members of one copy of <c>System.Text.Json</c>, whose older versions lack some.</summary>
    private sealed class Library
    {
        private readonly Type _element;
        private readonly Type _document;
        private readonly Type? _node;
        private readonly MethodInfo? _sameElements;
        private readonly MethodInfo? _sameNodes;
        private readonly Lazy<Func<string, object>> _parse;
        private readonly Lazy<Func<object, object?>> _toNode;

        public Library(Assembly assembly)
        {
            _element = assembly.GetType(ElementName, throwOnError: true)!;
            _document = assembly.GetType(DocumentName, throwOnError: true)!;
            _node = assembly.GetType(NodeName);
            _sameElements = _element.GetMethod("DeepEquals", [_element, _element]);
            _sameNodes = _node?.GetMethod("DeepEquals", [_node, _node]);
            _parse = new(FindParse);
            _toNode = new(FindToNode);
        }

        public object Unwrap(object json) =>
            _document.IsInstanceOfType(json) ? Get(json, _document, "RootElement")! : json;

        public string? TextOf(object json) =>
            !IsElement(json) ? (string?)Call(_node!, "ToJsonString", json, [null]) :
            HasValue(json) ? (string?)Call(_element, "GetRawText", json, []) :
            "undefined";

        public bool SameJson(object expected, object actual)
        {
            // One value is the same as itself, whichever version this is.
            if (expected.Equals(actual))
                return true;

            // A default JsonElement holds no JSON, so it equals only another.
            if (!HasValue(expected) || !HasValue(actual))
                return HasValue(expected) == HasValue(actual);

            if (_sameNodes is null)
            {
                // Going on without it would compare their members, which say little of the JSON.
                throw new NotSupportedException(
                    $"Shouldly compares System.Text.Json values by {NodeName}.DeepEquals, and can't find it in {_element.Assembly.FullName}. " +
                    "Reference version 8 or later of the System.Text.Json package, or register how to compare them before any test runs, " +
                    "with ShouldlyConfiguration.UseEquality.");
            }

            return (IsElement(expected), IsElement(actual)) switch
            {
                (true, true) => SameElement(expected, actual),
                (false, false) => SameNodes(expected, actual),
                (false, true) => SameNodeAndElement(expected, actual),
                (true, false) => SameNodeAndElement(actual, expected)
            };
        }

        private bool SameNodes(object? expected, object? actual) =>
            (bool)Invoke(_sameNodes!, null, [expected, actual])!;

        // Neither is turned into the other whole: an element may repeat a property name, which no node can, and a node may
        // nest deeper than the library will write.
        private bool SameNodeAndElement(object? node, object element)
        {
            var kind = KindOfElement(element);
            if (node is null)
                return kind == "Null";

            switch (node.GetType().FullName)
            {
                case ObjectName:
                    return kind == "Object" && SameObject(node, element);

                case ArrayName:
                    return kind == "Array" && SameArray(node, element);

                // Not by its text: a JsonValue can hold a Guid or a date, which more than one text stands for.
                case var _ when kind is "String" or "Number" or "True" or "False":
                    return SameNodes(node, _toNode.Value(element));

                default:
                    // A .NET array or object that a JsonValue wraps is read as the JSON it writes.
                    var document = _parse.Value(TextOf(node)!);
                    using ((IDisposable)document)
                        return SameElement(Unwrap(document), element);
            }
        }

        private bool SameObject(object node, object element)
        {
            RuntimeHelpers.EnsureSufficientExecutionStack();

            // By the names as they are, though a node may be set to find its properties in any case.
            var elementProperties = PropertiesOf(element);
            var nodeProperties = ((IEnumerable)node).Cast<object>().ToList();
            return nodeProperties.Count == elementProperties.Count &&
                   nodeProperties.All(property =>
                       elementProperties[(string)Get(property, property.GetType(), "Key")!].ToList() is [var value] &&
                       SameNodeAndElement(Get(property, property.GetType(), "Value"), value));
        }

        private bool SameArray(object node, object element)
        {
            RuntimeHelpers.EnsureSufficientExecutionStack();

            var nodeItems = ((IEnumerable)node).Cast<object?>().ToList();
            var elementItems = ItemsOf(element, "EnumerateArray").ToList();
            return nodeItems.Count == elementItems.Count &&
                   nodeItems.Zip(elementItems, SameNodeAndElement).All(same => same);
        }

        // JsonElement.DeepEquals came with version 9. In version 8 this walks objects and arrays as it does, and a string
        // or a number is compared as a node.
        private bool SameElement(object expected, object actual)
        {
            if (_sameElements is not null)
                return (bool)Invoke(_sameElements, null, [expected, actual])!;

            var kind = KindOfElement(expected);
            if (kind != KindOfElement(actual))
                return false;

            switch (kind)
            {
                case "Object":
                    // Properties are matched by name, in any order. Those that share a name are matched in the order they come in.
                    var actualProperties = PropertiesOf(actual);
                    var expectedProperties = PropertiesOf(expected);
                    return expectedProperties.Count == actualProperties.Count &&
                           expectedProperties.All(named => SameItems(named, actualProperties[named.Key]));

                case "Array":
                    return SameItems(ItemsOf(expected, "EnumerateArray"), ItemsOf(actual, "EnumerateArray"));

                case "String" or "Number":
                    return SameNodes(_toNode.Value(expected), _toNode.Value(actual));

                default:
                    // true, false and null are each the only value of their kind.
                    return true;
            }
        }

        private bool SameItems(IEnumerable<object> expected, IEnumerable<object> actual)
        {
            RuntimeHelpers.EnsureSufficientExecutionStack();

            var expectedItems = expected.ToList();
            var actualItems = actual.ToList();
            return expectedItems.Count == actualItems.Count &&
                   expectedItems.Zip(actualItems, SameElement).All(same => same);
        }

        private ILookup<string, object> PropertiesOf(object element) =>
            ItemsOf(element, "EnumerateObject").ToLookup(
                property => (string)Get(property, property.GetType(), "Name")!,
                property => Get(property, property.GetType(), "Value")!);

        private IEnumerable<object> ItemsOf(object element, string enumerate) =>
            ((IEnumerable)Call(_element, enumerate, element, [])!).Cast<object>();

        private string KindOfElement(object element) =>
            Get(element, _element, "ValueKind")!.ToString()!;

        private bool IsElement(object json) => _element.IsInstanceOfType(json);

        private bool HasValue(object json) =>
            !IsElement(json) || KindOfElement(json) != "Undefined";

        // The text may nest deeper than a parser allows by default, as what it was read from was allowed to.
        private Func<string, object> FindParse()
        {
            var optionsType = _element.Assembly.GetType(Namespace + "JsonDocumentOptions", throwOnError: true)!;
            var options = Activator.CreateInstance(optionsType)!;
            optionsType.GetProperty("MaxDepth")!.SetValue(options, int.MaxValue);
            var parse = _document.GetMethod("Parse", [typeof(string), optionsType])!;
            return json => Invoke(parse, null, [json, options])!;
        }

        private Func<object, object?> FindToNode()
        {
            var create = _element.Assembly.GetType(Namespace + "Nodes.JsonValue", throwOnError: true)!
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(method => method.Name == "Create" && !method.IsGenericMethod && method.GetParameters()[0].ParameterType == _element);
            return element => Invoke(create, null, [element, null]);
        }

        private static object? Get(object instance, Type type, string property) =>
            Invoke(type.GetProperty(property)!.GetMethod!, instance, []);

        private static object? Call(Type type, string method, object instance, object?[] arguments) =>
            Invoke(type.GetMethod(method)!, instance, arguments);

        private static object? Invoke(MethodInfo method, object? instance, object?[] arguments)
        {
            try
            {
                return method.Invoke(instance, arguments);
            }
            catch (TargetInvocationException e) when (e.InnerException is not null)
            {
                // A node can hold a value of the user's, which may throw. Surface that, as a direct call would.
                ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }
    }
}
#endif
