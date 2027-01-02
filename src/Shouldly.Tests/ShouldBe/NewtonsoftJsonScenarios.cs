using System.Reflection;
using System.Reflection.Emit;
using Newtonsoft.Json.Linq;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// Newtonsoft.Json tokens, which are compared by <c>JToken.DeepEquals</c> with no equality rule registered.
/// <see cref="ScopedEqualityRuleScenarios"/> has a rule that replaces it.
/// </summary>
public class NewtonsoftJsonScenarios
{
    private static readonly JObject Json = JObject.Parse("""{"Type":"MyAlgorithm","n":1,"arr":["x"],"o":{"a":1}}""");

    [Fact]
    public void TokensThatHoldTheSameJsonAreEqual()
    {
        Json["Type"].ShouldBe("MyAlgorithm");
        Json["n"].ShouldBe(1);
        Json.ShouldBe(JObject.Parse("""{"n":1,"o":{"a":1},"arr":["x"],"Type":"MyAlgorithm"}"""));
        new JArray(1, 2).ShouldBe(new JArray(1, 2));
        new JArray(1, 2).ShouldBe(new JArray(2, 1), ignoreOrder: true);
        ((object)new JValue(1)).ShouldBe(new JValue(1));
        Json["arr"]!.ShouldContain((JToken)"x");
        ((JToken)"x").ShouldBeOneOf([(JToken)"y", (JToken)"x"]);
        new List<JToken> { new JObject() }.ShouldBe([new JObject()]);
        new Dictionary<string, JToken> { ["a"] = 1 }.ShouldContainKeyAndValue("a", 1);
        Json["o"].ShouldBeEquivalentTo(JObject.Parse("""{"a":1}"""));
        new { Payload = Json["o"] }.ShouldBeEquivalentTo(new { Payload = JObject.Parse("""{"a":1}""") });
    }

    [Fact]
    public void TokensThatHoldOtherJsonAreNot()
    {
        Json["Type"].ShouldNotBe("WRONG");
        Json.ShouldNotBe(JObject.Parse("""{"b":2}"""));
        Json["arr"]!.ShouldNotContain((JToken)"WRONG");
        new JArray(1, 2).ShouldBeUnique();
        Json["Type"].ShouldNotBe(null);
    }

    // The assertions of #1533 come first. By the items of the tokens, almost all of these would pass.
    public static TheoryData<string, Action> Failures => new()
    {
        { "a single value", () => Json["Type"].ShouldBe("WRONG") },
        { "a number", () => Json["n"].ShouldBe(2) },
        { "an array's item", () => Json["arr"]!.ShouldContain((JToken)"WRONG") },
        { "ShouldNotBe", () => Json["Type"].ShouldNotBe("MyAlgorithm") },
        { "objects", () => JObject.Parse("""{"a":1}""").ShouldBe(JObject.Parse("""{"b":2}""")) },
        { "arrays", () => new JArray(1).ShouldBe(new JArray(2)) },
        { "arrays in any order", () => new JArray(1, 2).ShouldBe(new JArray(2, 3), ignoreOrder: true) },
        { "single values in any order", () => new JValue(1).ShouldBe(new JValue(2), ignoreOrder: true) },
        { "an empty array and object", () => new JArray().ShouldBe(new JObject()) },
        { "an empty array and object in any order", () => new JArray().ShouldBe(new JObject(), ignoreOrder: true) },
        { "declared as objects", () => ((object)new JValue(1)).ShouldBe(new JValue(2)) },
        { "ShouldNotContain", () => Json["arr"]!.ShouldNotContain((JToken)"x") },
        { "ShouldBeOneOf", () => ((JToken)"x").ShouldBeOneOf([(JToken)"y", (JToken)"z"]) },
        { "ShouldBeUnique", () => new JArray(1, 1).ShouldBeUnique() },
        { "ShouldBeSubsetOf", () => new JArray(1).ShouldBeSubsetOf(new JArray(2)) },
        { "a list's items", () => new List<JToken> { 1 }.ShouldBe([2]) },
        { "a dictionary's values", () => new Dictionary<string, JToken> { ["a"] = 1 }.ShouldContainKeyAndValue("a", 2) },
        { "a tuple's items", () => (1, (JToken)"x").ShouldBe((1, (JToken)"y")) },
        { "ShouldBeEquivalentTo", () => Json["n"].ShouldBeEquivalentTo(new JValue(2)) },
        { "a member of an object graph", () => new { Payload = Json["n"] }.ShouldBeEquivalentTo(new { Payload = (JToken)2 }) },
        { "a comparer", () => Json["o"].ShouldBe(JObject.Parse("""{"a":2}"""), JToken.EqualityComparer) }
    };

    [Theory]
    [MemberData(nameof(Failures), DisableDiscoveryEnumeration = true)]
    public void AnAssertionThatDoesNotHoldFails(string what, Action assertion) =>
        Should.Throw<ShouldAssertException>(assertion, what);

    [Fact]
    public void AnExceptionFromAValueInATokenIsItsOwn() =>
        Should.Throw<DivideByZeroException>(() => new JValue(new ThrowsWhenCompared()).ShouldBe(new JValue(new ThrowsWhenCompared())));

    // As trimming could leave a copy of the library that is merged into another. Walking the two would call them equal.
    [Fact]
    public void ATokenWithoutDeepEqualsIsNotCompared()
    {
        var exception = Should.Throw<NotSupportedException>(() => TokenOfAnotherCopy().ShouldBe(TokenOfAnotherCopy()));

        exception.Message.ShouldContain("ShouldlyConfiguration.UseEquality<JToken>(JToken.DeepEquals);");
    }

    [Fact]
    public void TokensOfTwoCopiesOfTheLibraryAreNotEqual()
    {
        TokenOfAnotherCopy().ShouldNotBe(new JValue(1));
        Should.Throw<ShouldAssertException>(() => TokenOfAnotherCopy().ShouldBe(new JValue(1)));
        Should.Throw<ShouldAssertException>(() => ((object)new JValue(1)).ShouldBe(TokenOfAnotherCopy()));
    }

    [Fact]
    public void FailureMessageShowsTokensAsJsonText()
    {
        var actual = JToken.Parse("""{"a":1}""");
        var expected = JToken.Parse("""{"b":1}""");

        var shouldBeMessage = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;
        shouldBeMessage.ShouldContain("""{"b":1}""");
        shouldBeMessage.ShouldContain("""{"a":1}""");
        shouldBeMessage.ShouldNotContain("[[[] (1)]]");

        var equivMessage = Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(expected)).Message;
        equivMessage.ShouldContain("""{"b":1}""");
        equivMessage.ShouldContain("""{"a":1}""");
        equivMessage.ShouldNotContain("[[[] (1)]]");
    }

    [Fact]
    public void LargeTokenFailureMessageIsTruncated()
    {
        var actual = new JArray(Enumerable.Range(0, 500).Select(i => new JObject { ["v"] = i }));
        var expected = new JArray(Enumerable.Range(0, 500).Select(i => new JObject { ["v"] = i + 1 }));

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;
        message.ShouldContain("(truncated to 1000 of ");
        message.ShouldContain("see ShouldlyConfiguration.MaxStringLengthInMessages)");
        message.Length.ShouldBeLessThan(5000);
    }

    private static object TokenOfAnotherCopy() => Activator.CreateInstance(AnotherCopy)!;

    private static readonly Type AnotherCopy = AssemblyBuilder.DefineDynamicAssembly(new("Merged"), AssemblyBuilderAccess.Run)
        .DefineDynamicModule("Merged")
        .DefineType("Newtonsoft.Json.Linq.JToken", TypeAttributes.Public, typeof(List<object>))
        .CreateType()!;

    private sealed class ThrowsWhenCompared : Uri
    {
        public ThrowsWhenCompared() : base("https://example.com") { }

        // What a token compares two of them by.
        public override string ToString() => throw new DivideByZeroException();
    }
}
