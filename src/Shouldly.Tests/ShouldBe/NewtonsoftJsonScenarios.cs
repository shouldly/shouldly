using Newtonsoft.Json.Linq;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// A Newtonsoft.Json <see cref="JToken"/> enumerates its children, which are tokens, and a single value has none, so
/// walked, any two values would be equal (issue #1533). Shouldly doesn't know the type: it compares two tokens by their
/// own equality, as it does any two values that enumerate their own kind (see <see cref="SelfEnumeratingScenarios"/>).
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
    public void ASingleValueIsComparedByValueInACollection()
    {
        Json["arr"]!.ShouldContain((JToken)"x");
        Json["arr"]!.ShouldNotContain((JToken)"WRONG");
        Json["arr"]!.ShouldBe(new List<JToken> { "x" });
        new List<JToken> { "a", 1 }.ShouldBe(["a", 1]);

        Should.Throw<ShouldAssertException>(() => Json["arr"]!.ShouldContain((JToken)"WRONG"));
        Should.Throw<ShouldAssertException>(() => Json["arr"]!.ShouldBe(new List<JToken> { "WRONG" }));
        Should.Throw<ShouldAssertException>(() => new List<JToken> { "a", 1 }.ShouldBe(["a", 2]));
    }

    // JObject, JArray and JProperty define no equality of their own.
    [Fact]
    public void ObjectsAndArraysAreComparedByReference()
    {
        Json.ShouldBe(Json);
        JObject.Parse("""{"a":1}""").ShouldNotBe(JObject.Parse("""{"b":2}"""));
        JArray.Parse("[1]").ShouldNotBe(JArray.Parse("[2]"));
        new JProperty("a", 1).ShouldNotBe(new JProperty("b", 1));
        JArray.Parse("[1,2]").ShouldBe(JArray.Parse("[2,1]"), ignoreOrder: true);
        JArray.Parse("[1,2]").ShouldBe(JArray.Parse("[1,2]"), JToken.EqualityComparer);

        Should.Throw<ShouldAssertException>(() => JObject.Parse("""{"a":1}""").ShouldBe(JObject.Parse("""{"b":2}""")));
        Should.Throw<ShouldAssertException>(() => JArray.Parse("[1]").ShouldBe(JArray.Parse("[2]")));
    }

    // As for any class that defines no equality, two that hold the same are different until a rule says otherwise.
    [Fact]
    public void ObjectsAndArraysThatHoldTheSameAreDifferent()
    {
        JObject.Parse("""{"a":1}""").ShouldNotBe(JObject.Parse("""{"a":1}"""));
        JArray.Parse("[1]").ShouldNotBe(JArray.Parse("[1]"));
        new[] { JArray.Parse("[1]") }.ShouldNotContain(JArray.Parse("[1]"));
        new[] { JArray.Parse("[1]"), JArray.Parse("[1]") }.ShouldBeUnique();
    }

    // Asked about its items, a single value has none.
    [Fact]
    public void ASingleValueHasNoItems()
    {
        Json["n"]!.ShouldBeEmpty();
        Json["n"]!.ShouldBe(new List<JToken>());
        Json["n"]!.ShouldBe(new JValue(2), ignoreOrder: true);
    }

    [Fact]
    public void ValueShouldFail() =>
        Verify.ShouldFail(() =>
            Json["Type"].ShouldBe("WRONG", "Some additional context"));

    // The message says what to register.
    [Fact]
    public void ObjectsShouldFail() =>
        Verify.ShouldFail(() =>
            JObject.Parse("""{"name":"Alice"}""").ShouldBe(JObject.Parse("""{"name":"Alice"}"""), "Some additional context"));

    [Fact]
    public void ContainsShouldFail() =>
        Verify.ShouldFail(() =>
            Json["arr"]!.ShouldContain((JToken)"WRONG", "Some additional context"));
}
