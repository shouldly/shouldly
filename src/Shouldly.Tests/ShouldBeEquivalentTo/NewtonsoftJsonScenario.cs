using Newtonsoft.Json.Linq;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

// A Newtonsoft.Json token is compared as JSON, whole, wherever it sits: walked, any two single values look alike.
public class NewtonsoftJsonScenario
{
    [Fact]
    public void ShouldCompareASingleValue()
    {
        ((JToken)"a").ShouldBeEquivalentTo((JToken)"a");
        Should.Throw<ShouldAssertException>(() => ((JToken)"a").ShouldBeEquivalentTo((JToken)"b"));
        Should.Throw<ShouldAssertException>(() => ((JToken)1).ShouldBeEquivalentTo((JToken)2));
    }

    [Fact]
    public void ShouldCompareObjectsAndArrays()
    {
        JObject.Parse("""{"a":1,"b":[2]}""").ShouldBeEquivalentTo(JObject.Parse("""{ "b": [2], "a": 1 }"""));
        Should.Throw<ShouldAssertException>(() => JObject.Parse("""{"a":1}""").ShouldBeEquivalentTo(JObject.Parse("""{"a":2}""")));
        Should.Throw<ShouldAssertException>(() => JArray.Parse("[1]").ShouldBeEquivalentTo(JArray.Parse("[2]")));
        Should.Throw<ShouldAssertException>(() => new JArray().ShouldBeEquivalentTo(new JObject()));
    }

    [Fact]
    public void ShouldCompareTokensInAGraph()
    {
        var subject = new Message { Id = 1, Body = JToken.Parse("""{"id":1}"""), Tags = ["a"] };

        subject.ShouldBeEquivalentTo(new Message { Id = 1, Body = JToken.Parse("""{ "id": 1 }"""), Tags = ["a"] });
        subject.ShouldBeEquivalentTo(new { Tags = new List<JToken> { "a" } });
        Should.Throw<ShouldAssertException>(() => subject.ShouldBeEquivalentTo(new { Tags = new List<JToken> { "b" } }));
    }

    // It enumerates as empty, and isn't a collection.
    [Fact]
    public void ShouldNotTakeASingleValueForAnEmptyCollection()
    {
        Should.Throw<ShouldAssertException>(() => new { Items = (JToken)1 }.ShouldBeEquivalentTo(new { Items = new List<JToken>() }));
        Should.Throw<ShouldAssertException>(() => new { Items = new List<JToken>() }.ShouldBeEquivalentTo(new { Items = (JToken)1 }));
    }

    [Fact]
    public void ShouldFailWhenATokenMemberDiffers()
    {
        var subject = new Message { Id = 1, Body = JToken.Parse("""{"id":1}"""), Tags = ["a"] };
        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(
                new Message { Id = 1, Body = JToken.Parse("""{"id":2}"""), Tags = ["b"] },
                "Some additional context"));
    }

    private class Message
    {
        public int Id { get; set; }
        public JToken? Body { get; set; }
        public List<JToken>? Tags { get; set; }
    }
}
