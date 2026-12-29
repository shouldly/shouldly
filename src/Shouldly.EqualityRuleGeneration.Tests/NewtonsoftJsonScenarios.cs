using Newtonsoft.Json.Linq;

namespace Shouldly.EqualityRuleGeneration.Tests;

/// <summary>
/// Newtonsoft.Json's tokens are compared as JSON in a project that references it, with nothing registered in code
/// (issue #1533).
/// </summary>
public class NewtonsoftJsonScenarios
{
    private static JObject Json() => JObject.Parse("""{"Type":"MyAlgorithm","n":1,"arr":["x"],"none":null}""");

    [Fact]
    public void ASingleValueIsComparedByValue()
    {
        Json()["Type"].ShouldBe("MyAlgorithm");
        Json()["n"].ShouldBe(1);
        Json()["Type"].ShouldNotBe("WRONG");

        Should.Throw<ShouldAssertException>(() => Json()["Type"].ShouldBe("WRONG"));
        Should.Throw<ShouldAssertException>(() => Json()["n"].ShouldBe(2));
        Should.Throw<ShouldAssertException>(() => Json()["n"].ShouldNotBe(1));
    }

    [Fact]
    public void ObjectsAndArraysAreComparedAsJson()
    {
        Json().ShouldBe(Json());
        JArray.Parse("[1,[2]]").ShouldBe(JArray.Parse("[1,[2]]"));

        Should.Throw<ShouldAssertException>(() => Json().ShouldNotBe(Json()));
        Should.Throw<ShouldAssertException>(() => JObject.Parse("""{"a":1}""").ShouldBe(JObject.Parse("""{"b":1}""")));
        Should.Throw<ShouldAssertException>(() => JArray.Parse("[1,[2]]").ShouldBe(JArray.Parse("[1,[3]]")));
        Should.Throw<ShouldAssertException>(() => new JArray().ShouldBe<JToken>(new JObject()));
    }

    [Fact]
    public void TokensAreComparedAsJsonInACollection()
    {
        Json()["arr"]!.ShouldContain((JToken)"x");
        new[] { Json() }.ShouldContain(Json());

        Should.Throw<ShouldAssertException>(() => Json()["arr"]!.ShouldContain((JToken)"WRONG"));
        Should.Throw<ShouldAssertException>(() => new[] { Json() }.ShouldNotContain(Json()));
        Should.Throw<ShouldAssertException>(() => new[] { Json(), Json() }.ShouldBeUnique());
    }

    [Fact]
    public void TokensAreComparedAsJsonInAnObjectGraph()
    {
        new { Id = 1, Body = Json() }.ShouldBeEquivalentTo(new { Id = 1, Body = Json() });

        var other = Json();
        other["arr"]![0] = "WRONG";
        Should.Throw<ShouldAssertException>(() =>
            new { Id = 1, Body = Json() }.ShouldBeEquivalentTo(new { Id = 1, Body = other }));
    }
}
