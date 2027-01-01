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

    private const int MaxDifferences = 10;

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

    /// <summary>
    /// Where two JSON values differ, reported by JSONPath, showing only the differing values at each path.
    /// </summary>
    public static string? DescribeDifferences(object? expected, object? actual)
    {
        if (expected is null || actual is null)
            return null;

        expected = CapturedSequence.Original(expected);
        actual = CapturedSequence.Original(actual);
        if (!IsJson(expected) || !IsJson(actual))
            return null;

        var library = LibraryOf(expected);
        if (library != LibraryOf(actual))
            return null;

        try
        {
            return library.DescribeDifferences(library.Unwrap(expected), library.Unwrap(actual));
        }
        catch (Exception ex) when (ex is ObjectDisposedException or NotSupportedException)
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

        public string? DescribeDifferences(object expected, object actual)
        {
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
                    var expKind = KindOfValue(exp, disposables, out var expVal);
                    var actKind = KindOfValue(act, disposables, out var actVal);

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
                        case "Object":
                            PushObjectChildren(path, expVal!, actVal!, work, lines, ref truncated);
                            if (truncated)
                                work.Clear();
                            break;

                        case "Array":
                            PushArrayChildren(path, expVal!, actVal!, work, lines, ref truncated);
                            if (truncated)
                                work.Clear();
                            break;

                        case "String":
                        case "Number":
                            if (!SameJson(expVal!, actVal!))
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

        private string KindOfValue(object? value, List<IDisposable> disposables, out object? normalized)
        {
            normalized = value;
            if (value is null)
                return "Null";

            if (IsElement(value))
                return KindOfElement(value);

            switch (value.GetType().FullName)
            {
                case ObjectName:
                    return "Object";
                case ArrayName:
                    return "Array";
                default:
                {
                    var document = _parse.Value(TextOf(value)!);
                    disposables.Add((IDisposable)document);
                    var root = Unwrap(document);
                    var kind = KindOfElement(root);
                    if (kind is "Object" or "Array")
                        normalized = root;
                    return kind;
                }
            }
        }

        private void PushObjectChildren(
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

        private void PushArrayChildren(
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

        private IEnumerable<(string Name, object? Value)> EnumerateObject(object jsonObject)
        {
            if (IsElement(jsonObject))
            {
                foreach (var property in ItemsOf(jsonObject, "EnumerateObject"))
                    yield return ((string)Get(property, property.GetType(), "Name")!, Get(property, property.GetType(), "Value"));
            }
            else
            {
                foreach (var property in (IEnumerable)jsonObject)
                    yield return ((string)Get(property, property.GetType(), "Key")!, Get(property, property.GetType(), "Value"));
            }
        }

        private List<object?> EnumerateArray(object jsonArray) =>
            IsElement(jsonArray)
                ? ItemsOf(jsonArray, "EnumerateArray").Cast<object?>().ToList()
                : ((IEnumerable)jsonArray).Cast<object?>().ToList();

        private string FormatValue(object? value) =>
            value is null ? "null" : StringHelpers.ShortenText(TextOf(value) ?? "null");

        private string? FormatScalarMismatch(string path, object expected, object actual)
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
            return prefix + text.Substring(start, end - start) + suffix;
        }

        private static string AppendProperty(string path, string name) =>
            IsSimpleIdentifier(name)
                ? $"{path}.{name}"
                : $"{path}[\"{EscapeJsonString(name)}\"]";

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

        private static string EscapeJsonString(string value)
        {
            var sb = new StringBuilder(value.Length);
            foreach (var c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (char.IsControl(c))
                            sb.Append($"\\u{(int)c:X4}");
                        else
                            sb.Append(c);
                        break;
                }
            }

            return sb.ToString();
        }

        public bool SameJson(object expected, object actual)
        {
            // One value is the same as itself, whichever version this is.
            if (expected.Equals(actual))
                return true;

            // A default JsonElement holds no JSON, so it equals only another.
            if (!HasValue(expected) || !HasValue(actual))
                return HasValue(expected) == HasValue(actual);

            if (_sameNodes is null)
                throw CannotCompare(NodeName);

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

        private bool SameElement(object expected, object actual) =>
            _sameElements is not null
                ? (bool)Invoke(_sameElements, null, [expected, actual])!
                : throw CannotCompare(ElementName);

        // Going on without the method would compare the values' members, which say little of the JSON.
        private NotSupportedException CannotCompare(string typeName) =>
            new($"Shouldly compares System.Text.Json values by {typeName}.DeepEquals, and can't find it in {_element.Assembly.FullName}. " +
                "Reference version 9 or later of the System.Text.Json package, or register how to compare them before any test runs, " +
                "with ShouldlyConfiguration.UseEquality.");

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
