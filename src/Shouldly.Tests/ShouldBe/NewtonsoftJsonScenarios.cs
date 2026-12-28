using Newtonsoft.Json.Linq;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// A Newtonsoft.Json <see cref="JToken"/> is an enumerable of its children, and a single value has none, so compared
/// as sequences any two values are equal (issue #1533). Shouldly compares two tokens as JSON, with nothing registered.
/// </summary>
public class NewtonsoftJsonScenarios
{
    private static readonly JObject Json = JObject.Parse("""{"Type":"MyAlgorithm","n":1,"arr":["x"],"none":null}""");

    [Fact]
    public void ASingleValueIsComparedByValue()
    {
        Json["Type"].ShouldBe("MyAlgorithm");
        Json["n"].ShouldBe(1);
        Json["Type"].ShouldNotBe("WRONG");
        Json["n"].ShouldNotBe(2);
        Json["n"].ShouldNotBe("1");
        Json["none"].ShouldBe(JValue.CreateNull());
        Json["none"].ShouldNotBe(0);

        Should.Throw<ShouldAssertException>(() => Json["Type"].ShouldBe("WRONG"));
        Should.Throw<ShouldAssertException>(() => Json["n"].ShouldBe(2));
        Should.Throw<ShouldAssertException>(() => Json["n"].ShouldNotBe(1));
        Should.Throw<ShouldAssertException>(() => ((object?)Json["n"]).ShouldBe(new JValue(2)));
    }

    [Fact]
    public void ObjectsAndArraysAreComparedAsJson()
    {
        JToken.Parse("""{"a":1,"b":[2]}""").ShouldBe(JToken.Parse("""{ "b": [2], "a": 1 }"""));
        JObject.Parse("""{"a":1,"b":[2]}""").ShouldBe(JObject.Parse("""{ "b": [2], "a": 1 }"""));
        JArray.Parse("[1,2]").ShouldBe(JArray.Parse("[1, 2]"));

        JToken.Parse("""{"a":1}""").ShouldNotBe(JToken.Parse("""{"b":1}"""));
        JToken.Parse("""{"a":1}""").ShouldNotBe(JToken.Parse("""{"a":2}"""));
        JToken.Parse("[]").ShouldNotBe(JToken.Parse("{}"));
        new JProperty("a", 1).ShouldNotBe(new JProperty("b", 1));

        Should.Throw<ShouldAssertException>(() => JObject.Parse("""{"a":1}""").ShouldBe(JObject.Parse("""{"b":2}""")));
        Should.Throw<ShouldAssertException>(() => JArray.Parse("[1]").ShouldBe(JArray.Parse("[2]")));
        Should.Throw<ShouldAssertException>(() => JArray.Parse("[1,2]").ShouldBe(JArray.Parse("[2,1]")));
    }

    [Fact]
    public void TokensAreComparedAsJsonWhereverTheySit()
    {
        Json["arr"]!.ShouldContain((JToken)"x");
        Json["arr"]!.ShouldNotContain((JToken)"WRONG");
        new List<JToken> { "a", 1 }.ShouldBe(["a", 1]);
        new Dictionary<string, JToken> { ["k"] = "a" }.ShouldContainKeyAndValue("k", "a");
        ((JToken)"a").ShouldBeOneOf(new JToken[] { "b", "a" });
        (1, (JToken)"a").ShouldBe((1, (JToken)"a"));

        Should.Throw<ShouldAssertException>(() => Json["arr"]!.ShouldContain((JToken)"WRONG"));
        Should.Throw<ShouldAssertException>(() => Json["arr"]!.ShouldNotContain((JToken)"x"));
        Should.Throw<ShouldAssertException>(() => new List<JToken> { "a", 1 }.ShouldBe(["a", 2]));
        Should.Throw<ShouldAssertException>(() => new Dictionary<string, JToken> { ["k"] = "a" }.ShouldContainKeyAndValue("k", "b"));
        Should.Throw<ShouldAssertException>(() => ((JToken)"a").ShouldBeOneOf(new JToken[] { "b", "c" }));
        Should.Throw<ShouldAssertException>(() => (1, (JToken)"a").ShouldBe((1, (JToken)"b")));
    }

    // A single value enumerates as empty, which doesn't make it an empty list, nor equal to every other value when the
    // order of the items is ignored.
    [Fact]
    public void ASingleValueIsNotACollection()
    {
        Json["n"]!.ShouldNotBe(new List<JToken>());
        ((object)Json["n"]!).ShouldNotBe(Array.Empty<int>());
        ((object)Array.Empty<int>()).ShouldNotBe(Json["n"]!);
        Json["n"]!.ShouldNotBe(Json["Type"]!, ignoreOrder: true);
        Json["n"]!.ShouldNotBe(new List<JToken>(), ignoreOrder: true);
        Json["n"]!.ShouldBe(new JValue(1), ignoreOrder: true);
        ((IEnumerable<JToken>)new JObject()).ShouldNotBe(new JArray(), ignoreOrder: true);

        Should.Throw<ShouldAssertException>(() => Json["n"]!.ShouldBe(new List<JToken>()));
        Should.Throw<ShouldAssertException>(() => Json["n"]!.ShouldBe(Json["Type"]!, ignoreOrder: true));
    }

    // An array or an object is a collection of tokens, and can be compared with another.
    [Fact]
    public void AnArrayCanBeComparedWithACollectionOfTokens()
    {
        Json["arr"]!.ShouldBe(new List<JToken> { "x" });
        Json["arr"]!.ShouldNotBe(new List<JToken> { "y" });
        JArray.Parse("[1,2]").ShouldBe(new JToken[] { 2, 1 }, ignoreOrder: true);
        JArray.Parse("[1,2]").ShouldBe(JArray.Parse("[2,1]"), ignoreOrder: true);
        JArray.Parse("[1,2]").ShouldNotBe(JArray.Parse("[2,2]"), ignoreOrder: true);
    }

    [Fact]
    public void ValueShouldFail() =>
        Verify.ShouldFail(() =>
            Json["Type"].ShouldBe("WRONG", "Some additional context"));

    [Fact]
    public void ObjectsShouldFail() =>
        Verify.ShouldFail(() =>
            JObject.Parse("""{"name":"Alice","roles":["admin"]}""").ShouldBe(JObject.Parse("""{"roles":["guest"],"name":"Alice"}"""), "Some additional context"));

    // JObject.Parse reads a date as one, and a string isn't one however alike they read.
    [Fact]
    public void ADateAndAStringShouldFail() =>
        Verify.ShouldFail(() =>
            JObject.Parse("""{"at":"2020-01-02T03:04:05"}""")["at"].ShouldBe("2020-01-02T03:04:05", "Some additional context"));

    [Fact]
    public void ContainsShouldFail() =>
        Verify.ShouldFail(() =>
            Json["arr"]!.ShouldContain((JToken)"WRONG", "Some additional context"));
}
