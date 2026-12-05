using System.Collections;
using System.Text.RegularExpressions;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class DictionaryScenario
{
    [Fact]
    public void ShouldPassWhenDictionariesMatch()
    {
        var subject = new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 };
        var expected = new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 };

        subject.ShouldBeEquivalentTo(expected);
    }

    [Fact]
    public void ShouldPassWhenDictionariesMatchInDifferentInsertionOrder()
    {
        var subject = new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 };
        var expected = new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 };

        subject.ShouldBeEquivalentTo(expected);
    }

    [Fact]
    public void ShouldPassWhenDictionaryValuesAreComplex()
    {
        var subject = new Dictionary<string, FakeObject> { ["a"] = new() { Id = 1, Name = "One" } };
        var expected = new Dictionary<string, FakeObject> { ["a"] = new() { Id = 1, Name = "One" } };

        subject.ShouldBeEquivalentTo(expected);
    }

    [Fact]
    public void ShouldPassWhenDictionaryValuesAreCollections()
    {
        var subject = new Dictionary<string, List<int>> { ["a"] = [1, 2] };
        var expected = new Dictionary<string, List<int>> { ["a"] = [1, 2] };

        subject.ShouldBeEquivalentTo(expected);
    }

    [Fact]
    public void ShouldFailWhenDictionaryIsTooShort()
    {
        var subject = new Dictionary<int, int>
        {
            [1] = 2,
            [2] = 3,
            [3] = 5
        };
        var expected = new Dictionary<int, int>
        {
            [1] = 2,
            [2] = 3,
            [3] = 5,
            [4] = 8
        };

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    [Fact]
    public void ShouldFailWhenDictionaryIsTooLong()
    {
        var subject = new Dictionary<int, int>
        {
            [1] = 2,
            [2] = 3,
            [3] = 5,
            [4] = 8,
            [5] = 13
        };
        var expected = new Dictionary<int, int>
        {
            [1] = 2,
            [2] = 3,
            [3] = 5,
            [4] = 8
        };

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    [Fact]
    public void ShouldFailWhenDictionaryValueDiffers()
    {
        var subject = new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 };
        var expected = new Dictionary<string, int> { ["a"] = 1, ["b"] = 3 };

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    // A dictionary and a list of its entries: the entries are matched in any order, each by its key and its value.
    [Fact]
    public void ShouldCompareADictionaryWithAListOfItsEntriesWithoutRegardToOrder()
    {
        var dictionary = new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 };
        var entries = new List<KeyValuePair<string, int>> { new("b", 2), new("a", 1) };

        dictionary.ShouldBeEquivalentTo(entries);
        entries.ShouldBeEquivalentTo(dictionary);

        Should.Throw<ShouldAssertException>(() =>
            dictionary.ShouldBeEquivalentTo(new List<KeyValuePair<string, int>> { new("b", 2), new("a", 9) }));
        Should.Throw<ShouldAssertException>(() =>
            new List<KeyValuePair<string, int>> { new("b", 2), new("a", 9) }.ShouldBeEquivalentTo(dictionary));
    }

    [Fact]
    public void ShouldCompareASortedDictionaryWithAListOfItsEntriesInOrder()
    {
        var sorted = new SortedDictionary<string, int> { ["b"] = 2, ["a"] = 1 };

        sorted.ShouldBeEquivalentTo(new List<KeyValuePair<string, int>> { new("a", 1), new("b", 2) });
        sorted.ShouldBeEquivalentTo(new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 });
        new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 }.ShouldBeEquivalentTo(sorted);
        Should.Throw<ShouldAssertException>(() =>
            sorted.ShouldBeEquivalentTo(new List<KeyValuePair<string, int>> { new("b", 2), new("a", 1) }));
    }

#if NET8_0_OR_GREATER
    // Regex.Match(...).Groups implements both IReadOnlyList<Group> and IReadOnlyDictionary<string, Group>, and its
    // non-generic IEnumerable.GetEnumerator() yields Group rather than KeyValuePair<string, Group>.
    [Fact]
    public void ShouldCompareRegexGroupCollections()
    {
        var first = Regex.Match("hello 42", @"(?<word>\w+) (?<num>\d+)").Groups;
        var same = Regex.Match("hello 42", @"(?<word>\w+) (?<num>\d+)").Groups;
        var different = Regex.Match("hello 99", @"(?<word>\w+) (?<num>\d+)").Groups;

        first.ShouldBeEquivalentTo(same);

        var ex = Should.Throw<ShouldAssertException>(() => first.ShouldBeEquivalentTo(different));
        ex.Message.ShouldContain("42");
        ex.Message.ShouldContain("99");
    }
#endif

    [Fact]
    public void ShouldCompareDictionaryImplementingMultipleIEnumerables()
    {
        var first = new MultiEnumerableDictionary(new() { ["a"] = 1, ["b"] = 2 });
        var same = new MultiEnumerableDictionary(new() { ["b"] = 2, ["a"] = 1 });
        var different = new MultiEnumerableDictionary(new() { ["a"] = 1, ["b"] = 99 });

        first.ShouldBeEquivalentTo(same);
        first.ShouldBeEquivalentTo(new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 });

        var ex = Should.Throw<ShouldAssertException>(() => first.ShouldBeEquivalentTo(different));
        ex.Message.ShouldContain("""["b"]""");
    }

    [Fact]
    public void ShouldCompareTwoOrderedDictionariesInOrder()
    {
        var descending = new SortedDictionary<string, int>(Comparer<string>.Create((x, y) => string.Compare(y, x, StringComparison.Ordinal)))
        {
            ["a"] = 1,
            ["b"] = 2
        };
        var ascending = new SortedDictionary<string, int> { ["a"] = 1, ["b"] = 2 };

        ascending.ShouldBeEquivalentTo(new SortedDictionary<string, int> { ["b"] = 2, ["a"] = 1 });
        Should.Throw<ShouldAssertException>(() => descending.ShouldBeEquivalentTo(ascending));
        descending.ShouldBeEquivalentTo(ascending, new EquivalencyOptions { IgnoreOrder = true });
        descending.ShouldBeEquivalentTo(new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 });

#if NET9_0_OR_GREATER
        var ba = new OrderedDictionary<string, int> { ["b"] = 2, ["a"] = 1 };
        var ab = new OrderedDictionary<string, int> { ["a"] = 1, ["b"] = 2 };

        ba.ShouldBeEquivalentTo(new OrderedDictionary<string, int> { ["b"] = 2, ["a"] = 1 });
        ba.ShouldBeEquivalentTo(new List<KeyValuePair<string, int>> { new("b", 2), new("a", 1) });
        ba.ShouldBeEquivalentTo(new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 });
        new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 }.ShouldBeEquivalentTo(ba);

        Should.Throw<ShouldAssertException>(() => ba.ShouldBeEquivalentTo(ab));
        ba.ShouldBeEquivalentTo(ab, new EquivalencyOptions { IgnoreOrder = true });
        Should.Throw<ShouldAssertException>(() => ba.ShouldBeEquivalentTo(new OrderedDictionary<string, int> { ["b"] = 2 }));
        Should.Throw<ShouldAssertException>(() => ba.ShouldBeEquivalentTo(new OrderedDictionary<string, int> { ["b"] = 99, ["a"] = 1 }));

        var nonGeneric = new System.Collections.Specialized.OrderedDictionary { ["b"] = 2, ["a"] = 1 };
        nonGeneric.ShouldBeEquivalentTo(ba);
        Should.Throw<ShouldAssertException>(() => nonGeneric.ShouldBeEquivalentTo(ab));
#endif
    }

    private sealed class MultiEnumerableDictionary(Dictionary<string, int> inner)
        : IEnumerable<string>, IReadOnlyDictionary<string, int>
    {
        public int this[string key] => inner[key];
        public IEnumerable<string> Keys => inner.Keys;
        public IEnumerable<int> Values => inner.Values;
        public int Count => inner.Count;
        public bool ContainsKey(string key) => inner.ContainsKey(key);
        public bool TryGetValue(string key, out int value) => inner.TryGetValue(key, out value);

        // Default enumerator yields keys (string), while IReadOnlyDictionary enumerates KeyValuePair<string, int>.
        public IEnumerator<string> GetEnumerator() => inner.Keys.GetEnumerator();
        IEnumerator<KeyValuePair<string, int>> IEnumerable<KeyValuePair<string, int>>.GetEnumerator() => inner.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
