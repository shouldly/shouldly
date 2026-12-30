using System.Collections.Specialized;
using System.Net;
using System.Web;

namespace Shouldly.Tests.ShouldBe.EnumerableType;

/// <summary>
/// A <see cref="NameValueCollection"/> enumerates only its keys. <c>ShouldBe</c> compares it as the dictionary it is,
/// from each key to the values added under it. See issue #1541.
/// </summary>
public class NameValueCollectionScenario
{
    [Fact]
    public void ValuesAreCompared()
    {
        Of(("foo", "1")).ShouldBe(Of(("foo", "1")));
        Of(("foo", "1")).ShouldNotBe(Of(("foo", "2")));
    }

    [Fact]
    public void KeysAreCompared()
    {
        Of(("foo", "1")).ShouldNotBe(Of(("bar", "1")));
        Of(("foo", "1")).ShouldNotBe(Of(("foo", "1"), ("bar", "1")));
        Of(("foo", "1"), ("bar", "1")).ShouldNotBe(Of(("foo", "1")));
        Of().ShouldBe(Of());
        Of().ShouldNotBe(Of(("foo", "1")));
    }

    // The documentation of NameValueCollection says that no order of its elements is guaranteed.
    [Fact]
    public void TheOrderOfTheKeysIsNotCompared() =>
        Of(("foo", "1"), ("bar", "2")).ShouldBe(Of(("bar", "2"), ("foo", "1")));

    [Fact]
    public void TheValuesOfAKeyAreComparedInOrder()
    {
        Of(("foo", "1"), ("bar", "0"), ("foo", "2")).ShouldBe(Of(("foo", "1"), ("foo", "2"), ("bar", "0")));
        Of(("foo", "1"), ("foo", "2")).ShouldNotBe(Of(("foo", "2"), ("foo", "1")));
        Of(("foo", "1"), ("foo", "2")).ShouldNotBe(Of(("foo", "1")));
        Of(("foo", "1"), ("foo", "1")).ShouldNotBe(Of(("foo", "1")));
    }

    // Both read as "1,2" through the indexer.
    [Fact]
    public void TwoValuesAreNotOneValueWithAComma() =>
        Of(("foo", "1"), ("foo", "2")).ShouldNotBe(Of(("foo", "1,2")));

    [Fact]
    public void ANullKeyIsAKey()
    {
        Of((null, "1")).ShouldBe(Of((null, "1")));
        Of((null, "1")).ShouldNotBe(Of((null, "2")));
        Of((null, "1")).ShouldNotBe(Of(("", "1")));
        Of((null, "1")).ShouldNotBe(Of());
    }

    [Fact]
    public void ANullValueIsNeitherEmptyNorMissing()
    {
        Of(("foo", null)).ShouldBe(Of(("foo", null)));
        Of(("foo", null)).ShouldNotBe(Of(("foo", "")));
        Of(("foo", null)).ShouldNotBe(Of());
        Of(("foo", null)).ShouldNotBe(Of(("bar", null)));
    }

    // As with a dictionary, ShouldBe compares the keys by its own rules, not by either collection's comparer.
    [Fact]
    public void KeysAreCaseSensitiveWhateverTheComparer()
    {
        Of(("foo", "1")).ShouldNotBe(Of(("FOO", "1")));

        var caseSensitive = new NameValueCollection(StringComparer.Ordinal) { { "foo", "1" }, { "FOO", "2" } };
        caseSensitive.ShouldBe(new NameValueCollection(StringComparer.Ordinal) { { "FOO", "2" }, { "foo", "1" } });
        caseSensitive.ShouldNotBe(new NameValueCollection(StringComparer.Ordinal) { { "FOO", "1" }, { "foo", "2" } });
    }

    [Fact]
    public void DerivedTypesAreCompared()
    {
        new WebHeaderCollection { { "Accept", "a" } }.ShouldBe(new WebHeaderCollection { { "Accept", "a" } });
        new WebHeaderCollection { { "Accept", "a" } }.ShouldNotBe(new WebHeaderCollection { { "Accept", "b" } });

        HttpUtility.ParseQueryString("a=1&b=2&a=3&flag").ShouldBe(HttpUtility.ParseQueryString("b=2&a=1&a=3&flag"));
        HttpUtility.ParseQueryString("a=1").ShouldNotBe(HttpUtility.ParseQueryString("a=2"));
        HttpUtility.ParseQueryString("flag").ShouldNotBe(HttpUtility.ParseQueryString("other"));

        // The container's type isn't compared, as it isn't for any other collection.
        HttpUtility.ParseQueryString("a=1").ShouldBe(Of(("a", "1")));
    }

    // One that is a sequence of its keys too is compared as one by the overloads for sequences, which must not leave its
    // values out either.
    [Fact]
    public void OneThatIsASequenceOfItsKeysIsComparedByItsEntries()
    {
        IEnumerable<string?> query = new KeySequence { { "a", "1" }, { "b", "2" } };

        query.ShouldBe(new KeySequence { { "b", "2" }, { "a", "1" } });
        query.ShouldBe(new KeySequence { { "b", "2" }, { "a", "1" } }, ignoreOrder: true);
        query.ShouldNotBe(new KeySequence { { "b", "9" }, { "a", "1" } });
        query.ShouldNotBe(new KeySequence { { "a", "1" }, { "b", "9" } });

        foreach (var ignoreOrder in new[] { false, true })
        {
            Should.Throw<ShouldAssertException>(() => query.ShouldBe(new KeySequence { { "b", "9" }, { "a", "1" } }, ignoreOrder))
                .Message.ShouldContain("""["b"] should be ["9"] but was ["2"]""");
        }

        // Against a list there are only the keys to compare.
        query.ShouldBe(["a", "b"]);
        query.ShouldNotBe(["a", "c"]);
    }

    internal sealed class KeySequence : NameValueCollection, IEnumerable<string?>
    {
        IEnumerator<string?> IEnumerable<string?>.GetEnumerator() => ((IEnumerable<string?>)AllKeys).GetEnumerator();
    }

    [Fact]
    public void ItIsComparedAtAnyDepth()
    {
        new[] { Of(("foo", "1")) }.ShouldBe([Of(("foo", "1"))]);
        new[] { Of(("foo", "1")) }.ShouldNotBe([Of(("foo", "2"))]);
        new[] { Of(("foo", "1")) }.ShouldContain(Of(("foo", "1")));
        new[] { Of(("foo", "1")) }.ShouldNotContain(Of(("foo", "2")));
        ("a", Of(("foo", "1"))).ShouldNotBe(("a", Of(("foo", "2"))));
    }

    [Fact]
    public void ItIsADictionaryFromKeyToValues()
    {
        ((object)Of(("a", "1"), ("a", "2"))).ShouldBe(new Dictionary<string, string[]> { ["a"] = ["1", "2"] });
        ((object)new Dictionary<string, string[]> { ["a"] = ["1", "2"] }).ShouldBe(Of(("a", "1"), ("a", "2")));

        ((object)Of(("a", "1"))).ShouldNotBe(new[] { "a" });
        ((object)new[] { "a" }).ShouldNotBe(Of(("a", "1")));
    }

    [Fact]
    public void ValueDiffersShouldFail()
    {
        var headers = Of(("foo", "1"), ("same", "0"), ("extra", "3"), ("extra", "4"));
        Verify.ShouldFail(() =>
            headers.ShouldBe(Of(("same", "0"), ("foo", "2"), ("missing", "5")), "Some additional context"));
    }

    [Fact]
    public void QueryStringShouldFail()
    {
        var query = HttpUtility.ParseQueryString("flag");
        Verify.ShouldFail(() =>
            query.ShouldBe(HttpUtility.ParseQueryString(""), "Some additional context"));
    }

    [Fact]
    public void ShouldNotBeShouldFail()
    {
        var headers = Of(("foo", "1"), ("bar", null));
        Verify.ShouldFail(() =>
            headers.ShouldNotBe(Of(("bar", null), ("foo", "1")), "Some additional context"));
    }

    private static NameValueCollection Of(params (string? Key, string? Value)[] entries)
    {
        var collection = new NameValueCollection();
        foreach (var (key, value) in entries)
            collection.Add(key, value);
        return collection;
    }
}
