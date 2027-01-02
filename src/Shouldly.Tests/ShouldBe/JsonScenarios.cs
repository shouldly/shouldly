using System.Text.Json;
using System.Text.Json.Nodes;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// System.Text.Json's values define no equality, and compared as the collections they look like they are equal by
/// shape alone, or unequal by reference. Shouldly compares two of them as JSON, with nothing registered.
/// </summary>
public class JsonScenarios
{
    private static JsonNode Node(string json) => JsonNode.Parse(json)!;

    private static JsonElement Element(string json) => JsonDocument.Parse(json).RootElement.Clone();

    [Fact]
    public void NodesWithTheSameJsonAreEqual()
    {
        Node("""{"name":"Alice","roles":["admin"]}""").ShouldBe(Node("""{ "roles": ["admin"], "name": "Alice" }"""));
        Node("[1,2,3]").ShouldBe(Node("[1, 2, 3]"));
        Node("1").ShouldBe(JsonValue.Create(1));
        new JsonObject { ["a"] = 1 }.ShouldBe(Node("""{"a":1}"""));
    }

    [Fact]
    public void NodesWithDifferentJsonAreNotEqual()
    {
        Node("""{"name":"Alice"}""").ShouldNotBe(Node("""{"name":"Bob"}"""));
        Node("""{"a":1}""").ShouldNotBe(Node("""{"b":1}"""));
        Node("[1,2,3]").ShouldNotBe(Node("[3,2,1]"));
        Node("\"1\"").ShouldNotBe(Node("1"));

        Should.Throw<ShouldAssertException>(() => Node("""{"name":"Alice"}""").ShouldBe(Node("""{"name":"Bob"}""")));
        Should.Throw<ShouldAssertException>(() => Node("[1,2,3]").ShouldNotBe(Node("[1, 2, 3]")));
    }

    // Both have no items, and they aren't the same JSON.
    [Fact]
    public void AnEmptyArrayIsNotAnEmptyObject()
    {
        Node("""{"a":[]}""").ShouldNotBe(Node("""{"a":{}}"""));
        Element("""{"a":[]}""").ShouldNotBe(Element("""{"a":{}}"""));
    }

    [Fact]
    public void ElementsAreComparedAsJson()
    {
        Element("""{"name":"Alice","roles":["admin"]}""").ShouldBe(Element("""{ "roles": ["admin"], "name": "Alice" }"""));
        Element("""{"name":"Alice"}""").ShouldNotBe(Element("""{"name":"Bob"}"""));
        Element("null").ShouldBe(Element("null"));
        Element("null").ShouldNotBe(Element("0"));

        default(JsonElement).ShouldBe(default);
        default(JsonElement).ShouldNotBe(Element("null"));
    }

    // An element is valid JSON to whatever read it, which may have allowed more than a parser does by default:
    // deeper nesting than 64, comments, trailing commas. Comparing it mustn't read its text again more strictly.
    [Fact]
    public void ElementsReadWithOptionsAParserDoesNotDefaultToAreCompared()
    {
        var nested = new string('[', 65) + new string(']', 65);
        var options = new JsonDocumentOptions { MaxDepth = 200, CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        JsonElement Read(string json) => JsonDocument.Parse(json, options).RootElement.Clone();

        Read(nested).ShouldBe(Read(nested));
        Read(nested).ShouldNotBe(Read($"[{nested}]"));
        Read("""{/* a comment */"a":[1,2,],}""").ShouldBe(Read("""{"a":[1,2]}"""));
        Read("""{/* a comment */"a":[1,2,],}""").ShouldNotBe(Read("""{"a":[1,3]}"""));

        // ReSharper disable once RedundantCast
        ((object)Read(nested)).ShouldBe(JsonNode.Parse(nested, documentOptions: options));
        // ReSharper disable once RedundantCast
        ((object)JsonNode.Parse("""{"a":[1,2]}""")!).ShouldBe(Read("""{/* a comment */"a":[1,2,],}"""));
        Should.Throw<ShouldAssertException>(() => Read(nested).ShouldBe(Read($"[{nested}]")));
    }

    // .NET 8 has no JsonElement.DeepEquals to compare with.
#if NET9_0_OR_GREATER
    // Shouldly walks two elements itself. This holds what it says to what .NET says.
    [Theory]
    [InlineData("""{"x":1,"x":2}""", """{"x":1,"x":2}""")]
    [InlineData("""{"x":1,"x":2}""", """{"x":1,"x":3}""")]
    [InlineData("""{"x":1,"x":2}""", """{"x":2,"x":1}""")]
    [InlineData("""{"x":1,"y":0,"x":2}""", """{"y":0,"x":1,"x":2}""")]
    [InlineData("""{"x":1,"x":2}""", """{"x":1}""")]
    [InlineData("""{"x":1}""", """{"x":1,"x":1}""")]
    [InlineData("""{"x":1}""", """{"x":1,"y":2}""")]
    [InlineData("""{"x":1,"y":2}""", """{"x":1}""")]
    [InlineData("""{"x":1}""", """{"y":1}""")]
    [InlineData("""{"x":1,"y":2}""", """{"y":2,"x":1}""")]
    [InlineData("[1,2]", "[1,2,3]")]
    [InlineData("[1,2,3]", "[1,2]")]
    [InlineData("[1,2]", "[2,1]")]
    [InlineData("[true]", "[true]")]
    [InlineData("[true]", "[false]")]
    [InlineData("[null]", "[false]")]
    [InlineData("[null]", "[null]")]
    [InlineData("""["a"]""", """["\u0061"]""")]
    [InlineData("""["a"]""", """["b"]""")]
    [InlineData("[1.0]", "[1]")]
    [InlineData("[1e2]", "[100]")]
    [InlineData("[1]", "[2]")]
    [InlineData("1", "\"1\"")]
    [InlineData("{}", "[]")]
    [InlineData("{}", "{}")]
    [InlineData("[]", "[]")]
    [InlineData("""{"a":[{"b":null,"c":[true,"s",1.5]}]}""", """{ "a": [ { "c": [true, "s", 1.5], "b": null } ] }""")]
    [InlineData("""{"a":[{"b":null,"c":[true,"s",1.5]}]}""", """{ "a": [ { "c": [true, "s", 2.5], "b": null } ] }""")]
    public void ElementsAreComparedAsDotNetComparesThem(string actual, string expected)
    {
        if (JsonElement.DeepEquals(Element(actual), Element(expected)))
        {
            Element(actual).ShouldBe(Element(expected));
            Element(expected).ShouldBe(Element(actual));
        }
        else
        {
            Element(actual).ShouldNotBe(Element(expected));
            Element(expected).ShouldNotBe(Element(actual));
        }
    }
#endif

    // An element may repeat a property name, which a node can't hold.
    [Fact]
    public void ElementsThatRepeatAPropertyNameAreCompared()
    {
        Element("""{"x":1,"x":2}""").ShouldBe(Element("""{ "x": 1, "x": 2 }"""));
        Element("""{"x":1,"x":2}""").ShouldNotBe(Element("""{"x":1,"x":3}"""));
        Element("""{"x":1,"x":2}""").ShouldNotBe(Element("""{"x":1}"""));
        Should.Throw<ShouldAssertException>(() => Element("""{"x":1,"x":2}""").ShouldBe(Element("""{"x":1,"x":3}""")))
            .Message.ShouldContain("""{"x":1,"x":3}""");
    }

    [Fact]
    public void ANodeAndAnElementAreComparedAsJson()
    {
        // ReSharper disable once RedundantCast
        ((object)Node("""{"a":1}""")).ShouldBe(Element("""{"a":1}"""));
        // ReSharper disable once RedundantCast
        ((object)Element("""{"a":1}""")).ShouldNotBe(Node("""{"a":2}"""));
        // ReSharper disable once RedundantCast
        ((object)Node("""{"a":1,"b":[true,false,null,"x",1.5]}""")).ShouldBe(Element("""{ "b": [true, false, null, "\u0078", 1.5], "a": 1 }"""));

        // What makes two numbers or strings the same is for the runtime to say. To .NET 8, 1.0 and 1 differ.
#if NET9_0_OR_GREATER
        // ReSharper disable once RedundantCast
        ((object)Node("[1.0]")).ShouldBe(Element("[1]"));
#endif
    }

    // Guid and DateTimeOffset values have more than one text. From .NET 9 the runtime compares the values.
#if NET9_0_OR_GREATER
    [Fact]
    public void AJsonValueHoldingAGuidOrADateIsComparedByItsValue()
    {
        var guid = Wrapped(Guid.Parse("11111111-2222-3333-4444-aaaaaaaaaaaa"));
        guid.ShouldBe(Element("\"11111111-2222-3333-4444-AAAAAAAAAAAA\""));
        guid.ShouldNotBe(Element("\"11111111-2222-3333-4444-BBBBBBBBBBBB\""));

        var date = Wrapped(new DateTimeOffset(2020, 1, 2, 0, 0, 0, TimeSpan.Zero));
        date.ShouldBe(Element("\"2020-01-02T00:00:00Z\""));
        date.ShouldNotBe(Element("\"2020-01-03T00:00:00Z\""));
    }
#endif

    // JsonValue.Create(new[] { 1 }) is the JSON [1] without being a JsonArray, and compares as that JSON.
    [Fact]
    public void AJsonValueWrappingAnArrayOrObjectIsComparedAsItsJson()
    {
        Wrapped(new[] { 1, 2 }).ShouldBe(Element("[1, 2]"));
        ((object)Element("[1, 2]")).ShouldBe(Wrapped(new[] { 1, 2 }));
        Wrapped(new Dictionary<string, int> { ["a"] = 1 }).ShouldBe(Element("""{"a":1}"""));

        Wrapped(new[] { 1, 2 }).ShouldNotBe(Element("[2, 1]"));
        Wrapped(new Dictionary<string, int> { ["a"] = 1 }).ShouldNotBe(Element("""{"a":2}"""));
        Wrapped(new[] { 1 }).ShouldNotBe(Element("""{"a":1}"""));
    }

    // System.Text.Json writes no more than 1000 levels of a node by default, but reads as many as it is told to.
    [Theory]
    [InlineData(1000)]
    [InlineData(1001)]
    public void ANodeAndAnElementAreComparedHoweverDeepTheyNest(int depth)
    {
        var options = new JsonDocumentOptions { MaxDepth = depth };
        string Nested(int value) => new string('[', depth) + value + new string(']', depth);
        using var same = JsonDocument.Parse(Nested(1), options);
        using var different = JsonDocument.Parse(Nested(2), options);
        var node = JsonNode.Parse(Nested(1), documentOptions: options)!;

        ((object)node).ShouldBe(same.RootElement);
        ((object)same.RootElement).ShouldBe(node);
        ((object)node).ShouldNotBe(different.RootElement);
    }

    // What it wraps may nest deeper than a parser allows by default, as an element read with a higher MaxDepth can.
    [Fact]
    public void AJsonValueWrappingDeeplyNestedJsonIsComparedAsItsJson()
    {
        var nested = new string('[', 65) + new string(']', 65);
        var options = new JsonDocumentOptions { MaxDepth = 200 };
        JsonElement Read(string json) => JsonDocument.Parse(json, options).RootElement.Clone();

        Wrapped(new[] { Read(nested) }).ShouldBe(Read($"[{nested}]"));
        Wrapped(new[] { Read(nested) }).ShouldNotBe(Read($"[[{nested}]]"));
    }

    private static object Wrapped<T>(T value) => JsonValue.Create(value)!;

    // A JsonElement may repeat a property name, which JsonObject cannot hold; comparing it against a JsonNode
    // must report inequality cleanly without throwing ArgumentException from JsonObject.Create.
    [Fact]
    public void ANodeAndADuplicateKeyElementAreComparedWithoutThrowingArgumentException()
    {
        var singleKeyNode = Node("""{"x":1}""");
        var duplicateKeyElement = Element("""{"x":1,"x":2}""");
        var duplicateSameValueElement = Element("""{"x":1,"x":1}""");
        var nestedDuplicateElement = Element("""{"a":{"x":1,"x":2}}""");
        var arrayDuplicateElement = Element("""[{"x":1,"x":2}]""");

        ((object)singleKeyNode).ShouldNotBe(duplicateKeyElement);
        ((object)duplicateKeyElement).ShouldNotBe(singleKeyNode);
        ((object)singleKeyNode).ShouldNotBe(duplicateSameValueElement);
        ((object)Node("""{"a":{"x":1}}""")).ShouldNotBe(nestedDuplicateElement);
        ((object)Node("""[{"x":1}]""")).ShouldNotBe(arrayDuplicateElement);

        var ex = Should.Throw<ShouldAssertException>(() => ((object)singleKeyNode).ShouldBe(duplicateKeyElement));
        ex.Message.ShouldContain("""{"x":1,"x":2}""");
        ex.Message.ShouldNotContain("same key");

        var reversed = Should.Throw<ShouldAssertException>(() => ((object)duplicateKeyElement).ShouldBe(singleKeyNode));
        reversed.Message.ShouldContain("""{"x":1,"x":2}""");
        reversed.Message.ShouldNotContain("same key");
    }

    [Fact]
    public void DocumentsAreComparedAsJson()
    {
        using var first = JsonDocument.Parse("""{"name":"Alice","roles":["admin"]}""");
        using var same = JsonDocument.Parse("""{ "roles": ["admin"], "name": "Alice" }""");
        using var different = JsonDocument.Parse("""{"name":"Bob"}""");
        using var nullDoc = JsonDocument.Parse("null");
        using var otherNullDoc = JsonDocument.Parse("null");

        first.ShouldBe(same);
        first.ShouldNotBe(different);
        nullDoc.ShouldBe(otherNullDoc);

        // Cross-type against JsonElement and JsonNode
        ((object)first).ShouldBe(Element("""{"roles":["admin"],"name":"Alice"}"""));
        ((object)Element("""{"roles":["admin"],"name":"Alice"}""")).ShouldBe(first);
        ((object)first).ShouldBe(Node("""{"roles":["admin"],"name":"Alice"}"""));
        ((object)Node("""{"roles":["admin"],"name":"Alice"}""")).ShouldBe(first);
        ((object)nullDoc).ShouldBe(Element("null"));
        ((object)nullDoc).ShouldNotBe(null);

        // Inside collections
        new[] { first }.ShouldBe([same]);

        // Failure message formats documents as JSON text rather than type + hash code.
        var ex = Should.Throw<ShouldAssertException>(() => first.ShouldBe(different));
        ex.Message.ShouldContain("""{"name":"Bob"}""");
        ex.Message.ShouldContain("""{"name":"Alice","roles":["admin"]}""");
        ex.Message.ShouldNotContain("System.Text.Json.JsonDocument");
    }

    [Fact]
    public void NullJsonElementAndNullJsonNodeAreHandledCleanly()
    {
        // Inside objects and arrays, JsonNode represents JSON null as a C# null reference.
        ((object)Node("""{"a":null}""")).ShouldBe(Element("""{"a":null}"""));
        ((object)Element("""{"a":null}""")).ShouldBe(Node("""{"a":null}"""));
        ((object)Node("[null,1]")).ShouldBe(Element("[null, 1]"));
        ((object)Element("[null, 1]")).ShouldBe(Node("[null,1]"));
        ((object)Node("""{"a":null}""")).ShouldNotBe(Element("""{"a":1}"""));
        ((object)Node("""{"a":null}""")).ShouldNotBe(Element("{}"));
        ((object)Node("{}")).ShouldNotBe(Element("""{"a":null}"""));

        // At top level, JsonNode.Parse("null") is C# null, distinct from a boxed JsonElement(ValueKind.Null).
        ((object)Element("null")).ShouldNotBe(null);
        ((object)Element("null")).ShouldNotBe(JsonNode.Parse("null"));
        ((object?)JsonNode.Parse("null")).ShouldNotBe(Element("null"));
        ((object)Element("null")).ShouldNotBe(Node("0"));
        ((object)Node("0")).ShouldNotBe(Element("null"));
    }

    // An empty JsonArray and an empty JsonObject differ, so they can't both equal an empty list. ShouldBeEquivalentTo
    // agrees, regardless of static type, overload, or ignoreOrder.
    [Fact]
    public void AJsonValueIsNotEqualToANonJsonCollection()
    {
        ((object)new JsonArray()).ShouldNotBe(new Dictionary<string, int>());
        ((object)new JsonArray()).ShouldNotBe(new List<JsonNode?>());
        ((object)new JsonObject()).ShouldNotBe(new Dictionary<string, int>());
        ((object)new JsonObject()).ShouldNotBe(new List<JsonNode?>());
        ((object)Element("[]")).ShouldNotBe(Array.Empty<int>());

        ((object)new JsonArray(1, 2)).ShouldNotBe(new List<JsonNode?> { 1, 2 });
        ((object)new JsonObject { ["a"] = 1 }).ShouldNotBe(new Dictionary<string, JsonNode?> { ["a"] = 1 });
        new object[] { new JsonArray(1, 2) }.ShouldNotBe([new List<JsonNode?> { 1, 2 }]);

        // Sequence overloads keep JSON atomic too.
        new JsonArray(1, 2).ShouldNotBe(new List<JsonNode?> { 1, 2 });
        new List<JsonNode?> { 1, 2 }.ShouldNotBe(new JsonArray(1, 2));
        new JsonArray(1, 2).ShouldNotBe(new List<JsonNode?> { 2, 1 }, ignoreOrder: true);
        new JsonObject { ["a"] = 1, ["b"] = 2 }.ShouldNotBe(new Dictionary<string, JsonNode?> { ["b"] = 2, ["a"] = 1 });

        Should.Throw<ShouldAssertException>(() => ((object)new JsonArray()).ShouldBe(new Dictionary<string, int>()));
        Should.Throw<ShouldAssertException>(() => new JsonArray(1, 2).ShouldBe(new List<JsonNode?> { 1, 2 }));
        Should.Throw<ShouldAssertException>(() => new JsonArray(1, 2).ShouldBe(new List<JsonNode?> { 2, 1 }, ignoreOrder: true));
        Should.Throw<ShouldAssertException>(() =>
            new JsonObject { ["a"] = 1 }.ShouldBe(new Dictionary<string, JsonNode?> { ["a"] = 1 }));

        // Explicit conversion compares the elements as a sequence, with each pair of nodes compared as JSON.
        new JsonArray(1, Node("""{"a":1}""")).ToList().ShouldBe(new List<JsonNode?> { 1, Node("""{ "a": 1 }""") });
    }

    [Fact]
    public void JsonIsComparedAsJsonWhereverItSits()
    {
        new List<JsonNode> { Node("""{"a":1}"""), Node("[1]") }.ShouldBe([Node("""{ "a": 1 }"""), Node("[ 1 ]")]);
        new Dictionary<string, JsonElement> { ["x"] = Element("""{"a":1}""") }
            .ShouldBe(new Dictionary<string, JsonElement> { ["x"] = Element("""{ "a": 1 }""") });
        (1, Node("""{"a":1}""")).ShouldBe((1, Node("""{ "a": 1 }""")));

        new List<JsonNode> { Node("""{"a":1}""") }.ShouldContain(Node("""{ "a": 1 }"""));
        new List<JsonNode> { Node("""{"a":1}""") }.ShouldNotContain(Node("""{ "a": 2 }"""));
        Should.Throw<ShouldAssertException>(() =>
            new List<JsonNode> { Node("""{"a":1}""") }.ShouldBe([Node("""{"a":2}""")]));
    }

    [Fact]
    public void NodesShouldFail() =>
        Verify.ShouldFail(() =>
            Node("""{"name":"Alice","roles":["admin"]}""").ShouldBe(Node("""{"name":"Bob","roles":["guest"]}"""), "Some additional context"));

    [Fact]
    public void ElementsShouldFail() =>
        Verify.ShouldFail(() =>
            Element("""{"name":"Alice"}""").ShouldBe(Element("""{"name":"Bob"}"""), "Some additional context"));

    [Fact]
    public void ListOfNodesShouldFail() =>
        Verify.ShouldFail(() =>
            new List<JsonNode> { Node("""{"a":1}"""), Node("""{"b":2}""") }
                .ShouldBe([Node("""{"a":1}"""), Node("""{"b":3}""")], "Some additional context"));

    [Fact]
    public void LargeJsonArraysReportDifferenceByPathAndTruncateText()
    {
        JsonArray MakeArray(int lastValue)
        {
            var array = new JsonArray();
            for (var i = 0; i < 3000; i++)
                array.Add(new JsonObject { ["id"] = i, ["v"] = i == 2999 ? lastValue : i });
            return array;
        }

        var actual = MakeArray(1);
        var expected = MakeArray(2);

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        message.ShouldContain("(truncated to 1000 of ");
        message.ShouldContain("see ShouldlyConfiguration.MaxStringLengthInMessages)");
        message.ShouldContain("$[2999].v should be 2 but was 1");
        message.ShouldNotContain("the first difference is after the 1000 items shown");
        message.Length.ShouldBeLessThan(5000);
    }

    [Fact]
    public void LargeNestedJsonObjectReportsDifferenceByJsonPath()
    {
        JsonObject MakeDoc(int lastValue)
        {
            var items = new JsonArray();
            for (var i = 0; i < 3000; i++)
                items.Add(new JsonObject { ["v"] = i == 2999 ? lastValue : i });
            return new JsonObject { ["items"] = items };
        }

        var actual = MakeDoc(1);
        var expected = MakeDoc(2);

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        message.ShouldContain("$.items[2999].v should be 2 but was 1");
        message.ShouldContain("see ShouldlyConfiguration.MaxStringLengthInMessages)");
        message.Length.ShouldBeLessThan(5000);
    }

    [Fact]
    public void JsonPathReportsMissingUnexpectedAndElementDifferences()
    {
        var missingMsg = Should.Throw<ShouldAssertException>(() =>
            Element("""{"a":1}""").ShouldBe(Element("""{"a":1,"b":2}"""))).Message;
        missingMsg.ShouldContain("$.b is missing");

        var unexpectedMsg = Should.Throw<ShouldAssertException>(() =>
            Element("""{"a":1,"c":3}""").ShouldBe(Element("""{"a":1}"""))).Message;
        unexpectedMsg.ShouldContain("$.c is not expected");

        var specialKeyMsg = Should.Throw<ShouldAssertException>(() =>
            Node("""{"first name":"Alice"}""").ShouldBe(Node("""{"first name":"Bob"}"""))).Message;
        specialKeyMsg.ShouldContain("""$["first name"] should be "Bob" but was "Alice""");

        var arrayExtraMsg = Should.Throw<ShouldAssertException>(() =>
            Node("[1,2,3]").ShouldBe(Node("[1,2]"))).Message;
        arrayExtraMsg.ShouldContain("$[2] is not expected");

        var arrayMissingMsg = Should.Throw<ShouldAssertException>(() =>
            Node("[1,2]").ShouldBe(Node("[1,2,3]"))).Message;
        arrayMissingMsg.ShouldContain("$[2] is missing");

        var manyDiffsActual = new JsonArray(Enumerable.Range(0, 20).Select(i => (JsonNode)i).ToArray());
        var manyDiffsExpected = new JsonArray(Enumerable.Range(100, 20).Select(i => (JsonNode)i).ToArray());
        var manyDiffsMsg = Should.Throw<ShouldAssertException>(() => manyDiffsActual.ShouldBe(manyDiffsExpected)).Message;
        manyDiffsMsg.ShouldContain("$[0] should be 100 but was 0");
        manyDiffsMsg.ShouldContain("$[9] should be 109 but was 9");
        manyDiffsMsg.ShouldNotContain("$[10]");
        manyDiffsMsg.ShouldContain("...");
    }

    [Fact]
    public void LongRootAndNestedJsonScalarsReportOffsetAndExcerpt()
    {
        var shared = new string('a', 1500);
        var rootActual = Node($"\"{shared}XXXX\"");
        var rootExpected = Node($"\"{shared}YYYY\"");

        var rootMsg = Should.Throw<ShouldAssertException>(() => rootActual.ShouldBe(rootExpected)).Message;
        rootMsg.ShouldContain("$ differs at character 1501:");
        rootMsg.ShouldContain("YYYY");
        rootMsg.ShouldContain("XXXX");
        rootMsg.Length.ShouldBeLessThan(5000);

        var nestedActual = Node($"{{\"text\":\"{shared}XXXX\"}}");
        var nestedExpected = Node($"{{\"text\":\"{shared}YYYY\"}}");

        var nestedMsg = Should.Throw<ShouldAssertException>(() => nestedActual.ShouldBe(nestedExpected)).Message;
        nestedMsg.ShouldContain("$.text differs at character 1501:");
        nestedMsg.ShouldContain("YYYY");
        nestedMsg.ShouldContain("XXXX");
        nestedMsg.Length.ShouldBeLessThan(5000);
    }
}
