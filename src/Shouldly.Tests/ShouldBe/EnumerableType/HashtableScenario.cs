using System.Collections;

namespace Shouldly.Tests.ShouldBe.EnumerableType;

public class HashtableScenario
{
    [Fact]
    public void HashtablesCompareValuesStructurallyAndWithoutRegardToOrder()
    {
        var actual = new Hashtable
        {
            ["a"] = new[] { 1, 2 },
            ["b"] = 3
        };
        var expected = new Hashtable
        {
            ["b"] = 3L,
            ["a"] = new List<int> { 1, 2 }
        };

        actual.ShouldBe(expected);
        actual.ShouldNotBe(new Hashtable
        {
            ["a"] = new[] { 1, 9 },
            ["b"] = 3
        });
    }

    [Fact]
    public void HashtableMatchesGenericDictionaryCrossType()
    {
        var hashtable = new Hashtable
        {
            ["a"] = new[] { 1, 2 },
            ["b"] = "hello"
        };
        var dictionary = new Dictionary<string, object?>
        {
            ["b"] = "hello",
            ["a"] = new[] { 1, 2 }
        };

        ((IEnumerable)hashtable).ShouldBe(dictionary);
        ((IEnumerable)dictionary).ShouldBe(hashtable);
    }

    [Fact]
    public void DictionaryEntryComparesStructurallyAndMatchesKeyValuePair()
    {
        new DictionaryEntry("a", new[] { 1, 2 }).ShouldBe(new DictionaryEntry("a", new[] { 1, 2 }));
        new DictionaryEntry("a", new[] { 1, 2 }).ShouldNotBe(new DictionaryEntry("a", new[] { 1, 3 }));

        ((object)new DictionaryEntry("a", new[] { 1, 2 })).ShouldBe(new KeyValuePair<string, int[]>("a", [1, 2]));
        ((object)new KeyValuePair<string, int[]>("a", [1, 2])).ShouldBe(new DictionaryEntry("a", new[] { 1, 2 }));
    }

    [Fact]
    public void DictionaryEntryFormatsLikeKeyValuePair()
    {
        var entry = new DictionaryEntry("a", 1);
        var other = new DictionaryEntry("a", 2);

        var ex = Should.Throw<ShouldAssertException>(() => entry.ShouldBe(other));
        ex.Message.ShouldContain("""["a" => 2]""");
        ex.Message.ShouldContain("""["a" => 1]""");
        ex.Message.ShouldNotContain("System.Collections.DictionaryEntry");
    }

    [Fact]
    public void HashtableFailureReportsByKeyDifferences()
    {
        var actual = new Hashtable
        {
            ["same"] = 1,
            ["changed"] = new[] { 1, 2 },
            ["extra"] = "unexpected"
        };
        var expected = new Hashtable
        {
            ["same"] = 1,
            ["changed"] = new[] { 1, 9 },
            ["missing"] = "needed"
        };

        var ex = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected));

        ex.Message.ShouldContain("""["changed"] should be [1, 9] but was [1, 2]""");
        ex.Message.ShouldContain("""["missing"] is missing""");
        ex.Message.ShouldContain("""["extra"] is not expected""");
        ex.Message.ShouldNotContain("System.Collections.DictionaryEntry");
    }

    [Fact]
    public void HashtableVsDictionaryFailureReportsByKeyDifferences()
    {
        var actual = new Hashtable { ["a"] = 1 };
        var expected = new Dictionary<string, int> { ["a"] = 2 };

        var ex = Should.Throw<ShouldAssertException>(() => ((IEnumerable)actual).ShouldBe(expected));

        ex.Message.ShouldContain("""["a"] should be 2 but was 1""");
        ex.Message.ShouldNotContain("System.Collections.DictionaryEntry");
    }

    [Fact]
    public void HashtableFailureExplainsReferenceComparedValuesUnderTheKey()
    {
        var actual = new Hashtable { ["k"] = new Named("same") };
        var expected = new Hashtable { ["k"] = new Named("same") };

        var ex = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected));

        ex.Message.ShouldContain("""["k"]""");
        ex.Message.ShouldContain("compares by reference");
    }

    // Formatting the failure must not walk the table into itself until the stack overflows.
    [Fact]
    public void HashtableThatHoldsItselfIsFormattedWithoutRecursingForever()
    {
        var actual = new Hashtable();
        actual["self"] = actual;

        var ex = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(new Hashtable()));

        ex.Message.ShouldContain("""["self" => [...]]""");
    }

    private sealed class Named(string name)
    {
        public string Name { get; } = name;
        public override string ToString() => Name;
    }
}
