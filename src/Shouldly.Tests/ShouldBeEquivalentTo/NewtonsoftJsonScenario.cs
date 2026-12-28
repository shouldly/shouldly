using Newtonsoft.Json.Linq;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

// Newtonsoft.Json's tokens enumerate their own kind (see SelfEnumeratingScenario). Shouldly doesn't know them.
public class NewtonsoftJsonScenario
{
    [Fact]
    public void ShouldCompareASingleValue()
    {
        ((JToken)"a").ShouldBeEquivalentTo((JToken)"a");
        Should.Throw<ShouldAssertException>(() => ((JToken)"a").ShouldBeEquivalentTo((JToken)"b"));
        Should.Throw<ShouldAssertException>(() => ((JToken)1).ShouldBeEquivalentTo((JToken)2));
    }

    // A JObject is a dictionary too, so it is compared key by key.
    [Fact]
    public void ShouldCompareAnObjectByKey()
    {
        JObject.Parse("""{"a":1}""").ShouldBeEquivalentTo(JObject.Parse("""{"a":1}"""));
        Should.Throw<ShouldAssertException>(() => JObject.Parse("""{"a":1}""").ShouldBeEquivalentTo(JObject.Parse("""{"a":2}""")));
        Should.Throw<ShouldAssertException>(() => JObject.Parse("""{"a":1}""").ShouldBeEquivalentTo(JObject.Parse("""{"b":1}""")));
        Should.Throw<ShouldAssertException>(() => new JArray().ShouldBeEquivalentTo(new JObject()));
        Should.Throw<ShouldAssertException>(() => new JObject().ShouldBeEquivalentTo(new JArray()));
    }

    // It defines no equality of its own, so only an equality rule can say that two are the same.
    [Fact]
    public void ShouldNotTakeTwoArraysForEquivalentWithoutARule()
    {
        Should.Throw<ShouldAssertException>(() => JArray.Parse("[1]").ShouldBeEquivalentTo(JArray.Parse("[2]")));
        JArray.Parse("[1]").ShouldBeEquivalentTo(JArray.Parse("[1]"), new EquivalencyOptions().UseEquality<JToken>(JToken.DeepEquals));
        Should.Throw<ShouldAssertException>(() => JArray.Parse("[1]").ShouldBeEquivalentTo(JArray.Parse("[2]"), new EquivalencyOptions().UseEquality<JToken>(JToken.DeepEquals)));
    }

    [Fact]
    public void ShouldFailWhenATokenMemberDiffers()
    {
        var subject = new Message { Id = 1, Body = JToken.Parse("""{"id":1,"to":["a"]}"""), Tags = ["a"] };
        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(
                new Message { Id = 1, Body = JToken.Parse("""{"id":2,"to":["a"]}"""), Tags = ["b"] },
                "Some additional context"));
    }

    private class Message
    {
        public int Id { get; set; }
        public JToken? Body { get; set; }
        public List<JToken>? Tags { get; set; }
    }
}
