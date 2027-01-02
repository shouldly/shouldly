namespace Shouldly.Tests.ShouldContain;

public class StringCollectionCaseNearMissTests
{
    [Fact]
    public void ArrayReportsCaseNearMissWithIndex()
    {
        var items = new[] { "Hello" };

        var exception = Should.Throw<ShouldAssertException>(() => items.ShouldContain("hello"));

        exception.Message.ShouldContain("found differing only in case at index 0");
        exception.Message.ShouldContain("\"Hello\"");
    }

    [Fact]
    public void ListReportsFirstCaseNearMissIndex()
    {
        var items = new List<string> { "world", "Hello", "HELLO" };

        var exception = Should.Throw<ShouldAssertException>(() => items.ShouldContain("hello"));

        exception.Message.ShouldContain("found differing only in case at index 1");
        exception.Message.ShouldContain("\"Hello\"");
    }

    [Fact]
    public void ObjectCollectionReportsStringCaseNearMiss()
    {
        var items = new object[] { 42, "Hello" };

        var exception = Should.Throw<ShouldAssertException>(() => items.ShouldContain("hello"));

        exception.Message.ShouldContain("found differing only in case at index 1");
        exception.Message.ShouldContain("\"Hello\"");
    }

    [Fact]
    public void ComparerOverloadReportsCaseNearMiss()
    {
        var items = new[] { "Hello" };

        var exception = Should.Throw<ShouldAssertException>(() => items.ShouldContain("hello", StringComparer.Ordinal));

        exception.Message.ShouldContain("found differing only in case at index 0");
        exception.Message.ShouldContain("\"Hello\"");
    }

    [Fact]
    public void SpanOverloadsReportCaseNearMissWithIndex()
    {
        var readOnlyException = Should.Throw<ShouldAssertException>(() =>
        {
            ReadOnlySpan<string> items = ["world", "Hello"];
            items.ShouldContain("hello");
        });
        readOnlyException.Message.ShouldContain("found differing only in case at index 1");
        readOnlyException.Message.ShouldContain("\"Hello\"");

        var spanException = Should.Throw<ShouldAssertException>(() =>
        {
            Span<string> items = ["world", "Hello"];
            items.ShouldContain("hello");
        });
        spanException.Message.ShouldContain("found differing only in case at index 1");
        spanException.Message.ShouldContain("\"Hello\"");
    }

    [Fact]
    public void UnorderedCollectionsReportCaseNearMissWithoutIndex()
    {
        var set = new HashSet<string> { "Hello" };
        var setException = Should.Throw<ShouldAssertException>(() => set.ShouldContain("hello"));
        setException.Message.ShouldContain("found differing only in case");
        setException.Message.ShouldNotContain("at index");
        setException.Message.ShouldContain("\"Hello\"");

        var keys = new Dictionary<string, int> { ["Hello"] = 1 }.Keys;
        var keysException = Should.Throw<ShouldAssertException>(() => keys.ShouldContain("hello"));
        keysException.Message.ShouldContain("found differing only in case");
        keysException.Message.ShouldNotContain("at index");
        keysException.Message.ShouldContain("\"Hello\"");
    }

    [Fact]
    public void SingleEnumerationSequenceIsEnumeratedOnce()
    {
        var enumerations = 0;

        IEnumerable<string> Items()
        {
            enumerations++;
            yield return "Hello";
        }

        var exception = Should.Throw<ShouldAssertException>(() => Items().ShouldContain("hello"));

        enumerations.ShouldBe(1);
        exception.Message.ShouldContain("found differing only in case at index 0");
    }

    [Fact]
    public void UnrelatedStringsOrNullElementsDoNotAddCaseHint()
    {
        var items = new string?[] { null, "Hello" };

        var unrelated = Should.Throw<ShouldAssertException>(() => items.ShouldContain("world"));
        unrelated.Message.ShouldNotContain("differing only in case");

        var nonNull = new string?[] { "Hello" };
        var missingNull = Should.Throw<ShouldAssertException>(() => nonNull.ShouldContain((string?)null));
        missingNull.Message.ShouldNotContain("differing only in case");
    }
}
