using System.Collections.Specialized;
using System.Net;
using System.Web;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

// A NameValueCollection enumerates only its keys. It is compared as the dictionary it is, from each key to the values
// added under it. See issue #1541.
public class NameValueCollectionScenario
{
    [Fact]
    public void ShouldPassWhenKeysAndValuesMatchInAnyOrder()
    {
        Of(("a", "1"), ("b", "2"), ("a", "3")).ShouldBeEquivalentTo(Of(("b", "2"), ("a", "1"), ("a", "3")));
        Of((null, "1"), ("b", null)).ShouldBeEquivalentTo(Of(("b", null), (null, "1")));
        Of().ShouldBeEquivalentTo(Of());
    }

    [Fact]
    public void ShouldFailWhenTheyDoNotMatch()
    {
        Differ(Of(("a", "1")), Of(("a", "2")));
        Differ(Of(("a", "1")), Of(("A", "1")));
        Differ(Of(("a", "1"), ("a", "2")), Of(("a", "2"), ("a", "1")));
        Differ(Of(("a", "1"), ("a", "2")), Of(("a", "1,2")));
        Differ(Of((null, "1")), Of((null, "2")));
        Differ(Of((null, "1")), Of(("", "1")));
        Differ(Of(("a", null)), Of(("a", "")));
        Differ(Of(("a", null)), Of());

        static void Differ(NameValueCollection one, NameValueCollection other)
        {
            Should.Throw<ShouldAssertException>(() => one.ShouldBeEquivalentTo(other));
            Should.Throw<ShouldAssertException>(() => other.ShouldBeEquivalentTo(one));
        }
    }

    [Fact]
    public void ShouldIgnoreTheOrderOfAKeysValuesWhenAskedTo() =>
        Of(("a", "1"), ("a", "2")).ShouldBeEquivalentTo(Of(("a", "2"), ("a", "1")), new EquivalencyOptions { IgnoreOrder = true });

    [Fact]
    public void ShouldCompareDerivedTypes()
    {
        new WebHeaderCollection { { "Accept", "a" } }.ShouldBeEquivalentTo(new WebHeaderCollection { { "Accept", "a" } });
        Should.Throw<ShouldAssertException>(() =>
            new WebHeaderCollection { { "Accept", "a" } }.ShouldBeEquivalentTo(new WebHeaderCollection { { "Accept", "b" } }));

        HttpUtility.ParseQueryString("a=1&b=2&flag").ShouldBeEquivalentTo(HttpUtility.ParseQueryString("b=2&a=1&flag"));
        HttpUtility.ParseQueryString("a=1").ShouldBeEquivalentTo(Of(("a", "1")));
        Should.Throw<ShouldAssertException>(() =>
            HttpUtility.ParseQueryString("a=1").ShouldBeEquivalentTo(HttpUtility.ParseQueryString("a=2")));
    }

    [Fact]
    public void ShouldCompareTheMembersADerivedTypeAdds()
    {
        new Headers { Source = "x", ["a"] = "1" }.ShouldBeEquivalentTo(new Headers { Source = "x", ["a"] = "1" });
        Should.Throw<ShouldAssertException>(() =>
            new Headers { Source = "x", ["a"] = "1" }.ShouldBeEquivalentTo(new Headers { Source = "y", ["a"] = "1" }));
        Should.Throw<ShouldAssertException>(() =>
            new Headers { Source = "x", ["a"] = "1" }.ShouldBeEquivalentTo(new Headers { Source = "x", ["a"] = "2" }));
    }

    [Fact]
    public void ShouldCompareItAsADictionaryFromKeyToValues()
    {
        Of(("a", "1"), ("a", "2")).ShouldBeEquivalentTo(new Dictionary<string, string[]> { ["a"] = ["1", "2"] });
        new Dictionary<string, string[]> { ["a"] = ["1", "2"] }.ShouldBeEquivalentTo(Of(("a", "1"), ("a", "2")));
        Should.Throw<ShouldAssertException>(() => Of(("a", "1")).ShouldBeEquivalentTo(new[] { "a" }));
        Should.Throw<ShouldAssertException>(() => new[] { "a" }.ShouldBeEquivalentTo(Of(("a", "1"))));
    }

    [Fact]
    public void ShouldLetARuleDecide()
    {
        var ignoringCase = new EquivalencyOptions().UseEquality<NameValueCollection>((x, y) =>
            string.Equals(x["a"], y["a"], StringComparison.OrdinalIgnoreCase));

        Of(("a", "x"), ("b", "1")).ShouldBeEquivalentTo(Of(("A", "X")), ignoringCase);
        HttpUtility.ParseQueryString("a=x").ShouldBeEquivalentTo(HttpUtility.ParseQueryString("a=X"), ignoringCase);
        Should.Throw<ShouldAssertException>(() => Of(("a", "x")).ShouldBeEquivalentTo(Of(("a", "y")), ignoringCase));
    }

    [Fact]
    public void ShouldFailWhenValuesDiffer()
    {
        var subject = new { Headers = Of(("a", "1"), ("b", "2"), ("b", "3"), ("c", "3"), ("d", "4"), ("same", "0")) };
        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(
                new { Headers = Of(("same", "0"), ("b", "2"), ("a", "9"), ("c", null), ("e", "5")) },
                "Some additional context"));
    }

    private static NameValueCollection Of(params (string? Key, string? Value)[] entries)
    {
        var collection = new NameValueCollection();
        foreach (var (key, value) in entries)
            collection.Add(key, value);
        return collection;
    }

    private class Headers : NameValueCollection
    {
        public string? Source { get; set; }
    }
}
