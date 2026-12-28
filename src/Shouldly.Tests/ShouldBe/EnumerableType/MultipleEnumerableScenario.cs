using System.Collections;

namespace Shouldly.Tests.ShouldBe.EnumerableType;

/// <summary>
/// A collection can implement more than one <c>IEnumerable&lt;T&gt;</c>, and its non-generic <c>IEnumerable</c>
/// enumerates only one of them. A failure message reads the items the assertion compared, whichever that is. See issue
/// #1537.
/// </summary>
public class MultipleEnumerableScenario
{
    [Fact]
    public void ADictionaryThatEnumeratesItsValuesFailsByKey()
    {
        IDictionary<string, int> actual = new ValueEnumeratingDictionary<int> { ["a"] = 1, ["b"] = 2, ["c"] = 3 };
        IDictionary<string, int> expected = new ValueEnumeratingDictionary<int> { ["a"] = 1, ["b"] = 5, ["d"] = 3 };

        DifferenceIn(() => actual.ShouldBe(expected))
            .ShouldBe([
                """["b"] should be 5 but was 2""",
                """["d"] is missing""",
                """["c"] is not expected"""
            ]);
    }

    [Fact]
    public void ADictionaryThatEnumeratesItsValuesFailsWithACustomComparer()
    {
        IDictionary<string, int> actual = new ValueEnumeratingDictionary<int> { ["a"] = 1 };
        IDictionary<string, int> expected = new ValueEnumeratingDictionary<int> { ["a"] = 2 };

        DifferenceIn(() => actual.ShouldBe(expected, EqualityComparer<KeyValuePair<string, int>>.Default))
            .ShouldBe(["""["a" => 2] is missing""", """["a" => 1] is not expected"""]);
    }

    [Fact]
    public void ADictionaryThatEnumeratesItsValuesFailsAgainstAListOfEntries()
    {
        IDictionary<string, int> actual = new ValueEnumeratingDictionary<int> { ["a"] = 1 };

        DifferenceIn(() => actual.ShouldBe([new("a", 2)]))
            .ShouldBe(["""["a"] should be 2 but was 1"""]);
    }

    [Fact]
    public void ADictionaryComparedAsItsValuesFailsByValue()
    {
        IEnumerable<int> actual = new ValueEnumeratingDictionary<int> { ["a"] = 1 };
        IEnumerable<int> expected = new ValueEnumeratingDictionary<int> { ["b"] = 2 };

        DifferenceIn(() => actual.ShouldBe(expected))
            .ShouldBe(["2 is missing", "1 is not expected"]);
    }

    // Compared as the type itself, as an object or inside another collection, so no IEnumerable<T> was chosen.
    [Fact]
    public void DictionariesThatEnumerateTheirValuesAreComparedByKey()
    {
        var actual = new ValueEnumeratingDictionary<int> { ["a"] = 1, ["b"] = 2 };
        var same = new ValueEnumeratingDictionary<int> { ["b"] = 2, ["a"] = 1 };
        var otherKeys = new ValueEnumeratingDictionary<int> { ["a"] = 1, ["c"] = 2 };

        actual.ShouldBe(same);
        actual.ShouldNotBe(otherKeys);
        ((object)actual).ShouldBe(same);
        ((object)actual).ShouldNotBe(otherKeys);
        new[] { actual }.ShouldBe([same]);
        new[] { actual }.ShouldNotBe([otherKeys]);
    }

    [Fact]
    public void ADictionaryThatEnumeratesItsValuesEqualsAnyOtherKindOfDictionaryWithItsEntries()
    {
        object actual = new ValueEnumeratingDictionary<int> { ["a"] = 1, ["b"] = 2 };

        actual.ShouldBe(new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 });
        new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 }.ShouldBe<object>(actual);
        actual.ShouldBe(new Hashtable { ["b"] = 2, ["a"] = 1 });
        actual.ShouldNotBe(new Dictionary<string, int> { ["b"] = 2, ["c"] = 1 });
    }

    [Fact]
    public void ADictionaryThatEnumeratesItsValuesAndKeepsAnOrderIsComparedByKeyInOrder()
    {
        var actual = new OrderedValueEnumeratingDictionary { ["a"] = 1, ["b"] = 1 };

        actual.ShouldBe(new OrderedValueEnumeratingDictionary { ["a"] = 1, ["b"] = 1 });
        actual.ShouldNotBe(new OrderedValueEnumeratingDictionary { ["b"] = 1, ["a"] = 1 });

        DifferenceIn(() => actual.ShouldBe(new OrderedValueEnumeratingDictionary { ["a"] = 1, ["c"] = 1 }))
            .ShouldBe(["""[["a" => 1], *["b" => 1]*]"""]);
    }

    [Fact]
    public void ADictionaryThatEnumeratesItsValuesIsShownByItsEntries()
    {
        var actual = new ValueEnumeratingDictionary<int> { ["a"] = 1 };
        var expected = new ValueEnumeratingDictionary<int> { ["b"] = 1 };

        Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected))
            .Message.ShouldBe(
                """
                actual
                    should be
                [["b" => 1]]
                    but was
                [["a" => 1]]
                    difference
                ["b"] is missing
                ["a"] is not expected
                """,
                StringCompareShould.IgnoreLineEndings);
    }

    [Fact]
    public void ADictionaryThatEnumeratesItsValuesNestedInAListIsShownByItsEntries()
    {
        var actual = new[] { new ValueEnumeratingDictionary<int> { ["a"] = 1 } };

        DifferenceIn(() => actual.ShouldBe([new() { ["b"] = 1 }]))
            .ShouldBe(["""[*[["a" => 1]]*]"""]);
    }

    [Fact]
    public void ACustomAssertionShowsADictionaryThatEnumeratesItsValuesByItsEntries()
    {
        var actual = new ValueEnumeratingDictionary<int> { ["a"] = 1 };
        var expected = new ValueEnumeratingDictionary<int> { ["b"] = 1 };

        var message = ShouldAssertException.For(actual, null, "actual", "ShouldMatchStock").Expected(expected).Message;

        message.ShouldContain("""[["a" => 1]]""");
        message.ShouldContain("""[["b" => 1]]""");
    }

    // As in ShouldBeEquivalentTo, a dictionary is read as it enumerates itself against anything but a dictionary.
    [Fact]
    public void ADictionaryThatEnumeratesItsValuesEqualsAListOfThem()
    {
        var actual = new ValueEnumeratingDictionary<int> { ["a"] = 1, ["b"] = 2 };

        actual.ShouldBe([2, 1]);
        ((object)actual).ShouldBe(new[] { 2, 1 });
        actual.ShouldBeEquivalentTo(new[] { 2, 1 });
    }

    [Fact]
    public void ADictionaryDerivedFromOneThatEnumeratesItsEntriesIsComparedByKey()
    {
        new ValueEnumeratingSubclass { ["a"] = 1 }.ShouldBe(new ValueEnumeratingSubclass { ["a"] = 1 });
        new ValueEnumeratingSubclass { ["a"] = 1 }.ShouldNotBe(new ValueEnumeratingSubclass { ["b"] = 1 });
    }

    [Fact]
    public void ASequenceOfTwoTypesFailsInOrder()
    {
        IEnumerable<string> actual = new NumbersAndNames(1, 2);
        IEnumerable<string> expected = new NumbersAndNames(1, 3);

        DifferenceIn(() => actual.ShouldBe(expected))
            .ShouldBe(["""["#1", *"#2"*]"""]);
    }

    [Fact]
    public void ASequenceOfTwoTypesFailsIgnoringOrder()
    {
        IEnumerable<string> actual = new NumbersAndNames(1, 2);
        IEnumerable<string> expected = new NumbersAndNames(3, 1);

        Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected, ignoreOrder: true))
            .Message.ShouldContain("""["#3"]""");
    }

    // The lines of the failure message under "difference".
    private static string[] DifferenceIn(Action assertion) =>
    [
        .. Should.Throw<ShouldAssertException>(assertion).Message
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .SkipWhile(line => line != "    difference")
            .Skip(1)
    ];

    /// <summary>
    /// An <c>ICollection&lt;string&gt;</c>, so that the assertion doesn't capture it, whose non-generic enumerator
    /// yields numbers.
    /// </summary>
    private sealed class NumbersAndNames(params int[] numbers) : ICollection<string>, IEnumerable<int>
    {
        private IEnumerable<string> Names => numbers.Select(number => $"#{number}");

        public int Count => numbers.Length;
        public bool IsReadOnly => true;
        public void Add(string item) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public bool Contains(string item) => Names.Contains(item);
        public void CopyTo(string[] array, int arrayIndex) => Names.ToList().CopyTo(array, arrayIndex);
        public bool Remove(string item) => throw new NotSupportedException();
        IEnumerator<string> IEnumerable<string>.GetEnumerator() => Names.GetEnumerator();
        IEnumerator<int> IEnumerable<int>.GetEnumerator() => numbers.AsEnumerable().GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => numbers.GetEnumerator();
    }

    /// <summary>A dictionary of .NET's own given another enumerator, which its non-generic one agrees with.</summary>
    private sealed class ValueEnumeratingSubclass : Dictionary<string, int>, IEnumerable<int>
    {
        IEnumerator<int> IEnumerable<int>.GetEnumerator() => Values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => Values.GetEnumerator();
    }

    /// <summary>A dictionary that keeps an order, as an <c>IReadOnlyList&lt;T&gt;</c> of its values.</summary>
    private sealed class OrderedValueEnumeratingDictionary : IReadOnlyDictionary<string, int>, IReadOnlyList<int>
    {
        private readonly List<KeyValuePair<string, int>> _entries = [];

        public int this[string key]
        {
            get => _entries.Single(entry => entry.Key == key).Value;
            set => _entries.Add(new(key, value));
        }

        public int this[int index] => _entries[index].Value;
        public IEnumerable<string> Keys => _entries.Select(entry => entry.Key);
        public IEnumerable<int> Values => _entries.Select(entry => entry.Value);
        public int Count => _entries.Count;
        public bool ContainsKey(string key) => Keys.Contains(key);
        public bool TryGetValue(string key, out int value) => throw new NotSupportedException();
        public IEnumerator<int> GetEnumerator() => Values.GetEnumerator();
        IEnumerator<KeyValuePair<string, int>> IEnumerable<KeyValuePair<string, int>>.GetEnumerator() => _entries.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
