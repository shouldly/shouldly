using Newtonsoft.Json.Linq;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// Newtonsoft.Json tokens with no equality rule to compare them by, which this project doesn't register.
/// <see cref="ScopedEqualityRuleScenarios"/> has those with one.
/// </summary>
public class NewtonsoftJsonScenarios
{
    private static readonly JObject Json = JObject.Parse("""{"Type":"MyAlgorithm","n":1,"arr":["x"],"o":{"a":1}}""");

    // The assertions of #1533 come first. All but those on different numbers of items passed, or failed, by shape alone.
    public static TheoryData<string, Action> Comparisons => new()
    {
        { "a single value", () => Json["Type"].ShouldBe("WRONG") },
        { "a number", () => Json["n"].ShouldBe(2) },
        { "an array's item", () => Json["arr"]!.ShouldContain((JToken)"WRONG") },
        { "an equal value", () => Json["Type"].ShouldBe("MyAlgorithm") },
        { "ShouldNotBe", () => Json["Type"].ShouldNotBe("WRONG") },
        { "objects", () => Json.ShouldBe(JObject.Parse("""{"b":2}""")) },
        { "arrays", () => new JArray(1).ShouldBe(new JArray(2)) },
        { "arrays in any order", () => new JArray(1, 2).ShouldBe(new JArray(2, 3), ignoreOrder: true) },
        { "single values in any order", () => new JValue(1).ShouldBe(new JValue(2), ignoreOrder: true) },
        { "an empty array and object in any order", () => new JArray().ShouldBe(new JObject(), ignoreOrder: true) },
        { "declared as objects", () => ((object)new JValue(1)).ShouldBe(new JValue(2)) },
        { "ShouldNotContain", () => Json["arr"]!.ShouldNotContain((JToken)"WRONG") },
        { "ShouldBeOneOf", () => ((JToken)"x").ShouldBeOneOf([(JToken)"y", (JToken)"z"]) },
        { "ShouldBeUnique", () => new JArray(1, 2).ShouldBeUnique() },
        { "ShouldBeSubsetOf", () => new JArray(1).ShouldBeSubsetOf(new JArray(2)) },
        { "a list's items", () => new List<JToken> { 1 }.ShouldBe([2]) },
        { "a dictionary's values", () => new Dictionary<string, JToken> { ["a"] = 1 }.ShouldContainKeyAndValue("a", 2) },
        { "a tuple's items", () => (1, (JToken)"x").ShouldBe((1, (JToken)"y")) },
        { "ShouldBeEquivalentTo", () => Json["n"].ShouldBeEquivalentTo(new JValue(2)) },
        { "a member of an object graph", () => new { Payload = Json["n"] }.ShouldBeEquivalentTo(new { Payload = (JToken)2 }) }
    };

    [Theory]
    [MemberData(nameof(Comparisons), DisableDiscoveryEnumeration = true)]
    public void ComparingTokensWithoutARuleSaysHowToAddOne(string what, Action comparison)
    {
        var exception = Should.Throw<InvalidOperationException>(comparison, what);

        exception.Message.ShouldContain("ShouldlyConfiguration.UseEquality<JToken>(JToken.DeepEquals);");
    }

    [Fact]
    public void TheMessageNamesTheTypes() =>
        Should.Throw<InvalidOperationException>(() => Json.ShouldBe(new JObject()))
            .Message.ShouldStartWith("Shouldly can't compare a JObject with a JObject, as no equality rule says when two Newtonsoft.Json tokens are equal.");

    [Fact]
    public void WhatNeedsNoRuleIsLeftAlone()
    {
        ((string?)Json["Type"]).ShouldBe("MyAlgorithm");
        Json.Value<int>("n").ShouldBe(1);

        Json.ShouldBe(Json);
        Json.ShouldBeEquivalentTo(Json);
        Json["arr"].ShouldBeSameAs(Json["arr"]);
        Json["missing"].ShouldBeNull();
        Json["Type"].ShouldNotBeNull();
        Json["Type"].ShouldNotBe(null);
        Json["arr"]!.ShouldHaveSingleItem();
        new JArray().ShouldBeEmpty();
        Json.ShouldBeOfType<JObject>();
        Json["Type"].ShouldBe("MyAlgorithm", JToken.EqualityComparer);
        Json["o"].ShouldBeEquivalentTo(JObject.Parse("""{"a":1}"""), new EquivalencyOptions().UseEquality<JToken>(JToken.DeepEquals));
    }

    // Their messages compare the values again, to say what differs.
    public static TheoryData<string, Action> OtherFailures => new()
    {
        { "null", () => Json["Type"].ShouldBeNull() },
        { "compared with null", () => Json["Type"].ShouldBe(null) },
        { "not the same", () => new JArray(1).ShouldBeSameAs(new JArray(1)) },
        { "another type", () => Json.ShouldBeOfType<JArray>() },
        { "not empty", () => Json["arr"].ShouldBeEmpty() },
        { "more than one item", () => new JArray(1, 2).ShouldHaveSingleItem() },
        { "a predicate", () => new JArray(1, 2).ShouldAllBe(token => token.Type == JTokenType.String) },
        { "a token after the first difference", () => new object[] { 1, new JValue("a") }.ShouldBe([2, new JValue("b")]) },
        { "a value and a comparer", () => Json["Type"].ShouldBe("WRONG", JToken.EqualityComparer) },
        { "an object and a comparer", () => Json["o"].ShouldBe(JObject.Parse("""{"a":2}"""), JToken.EqualityComparer) },
        { "an array and a comparer", () => ((JToken)new JArray(1, 2)).ShouldBe(new JArray(1, 3), JToken.EqualityComparer) },
        { "items and a comparer", () => new List<JToken> { 1, 2 }.ShouldBe([1, 3], JToken.EqualityComparer) },
        { "nested items and a comparer", () => new List<JToken> { new JArray(1, 2) }.ShouldBe([new JArray(1, 3)], JToken.EqualityComparer) },
        { "items in any order and a comparer", () => new List<JToken> { 1, 2 }.ShouldBe([3, 1], JToken.EqualityComparer, ignoreOrder: true) },
        { "ShouldNotBe and a comparer", () => Json["Type"].ShouldNotBe("MyAlgorithm", JToken.EqualityComparer) },
        { "ShouldContain and a comparer", () => Json["arr"]!.ShouldContain((JToken)"WRONG", JToken.EqualityComparer) },
        { "an option's rule", () => Json.ShouldBeEquivalentTo(new JObject(), new EquivalencyOptions().UseEquality<JToken>(JToken.DeepEquals)) },
        { "an option's rule for a member", () => new { Payload = Json["arr"] }.ShouldBeEquivalentTo(new { Payload = new JArray(2) }, new EquivalencyOptions().UseEquality<JToken>(JToken.DeepEquals)) }
    };

    [Theory]
    [MemberData(nameof(OtherFailures), DisableDiscoveryEnumeration = true)]
    public void AFailureThatNeedsNoRuleKeepsItsOwnMessage(string what, Action assertion) =>
        Should.Throw<ShouldAssertException>(assertion, what).Message.ShouldNotBeNullOrWhiteSpace();
}
