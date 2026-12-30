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

    // Against anything but a dictionary its values are compared, so they are what the message shows.
    [Fact]
    public void ADictionaryComparedByItsValuesIsShownByThem()
    {
        object actual = new ValueEnumeratingDictionary<int> { ["a"] = 1 };
        object same = new[] { 1 };
        object other = new[] { 2 };

        MessageOf(() => actual.ShouldBe(other)).ShouldBe(
            """
            actual
                should be
            [2]
                but was
            [1]
                difference
            2 is missing
            1 is not expected
            """,
            StringCompareShould.IgnoreLineEndings);
        MessageOf(() => actual.ShouldNotBe(same)).ShouldBe(
            """
            actual
                should not be
            [1]
                but was
            """,
            StringCompareShould.IgnoreLineEndings);
        MessageOf(() => same.ShouldNotBe(actual)).ShouldBe(
            """
            same
                should not be
            [1]
                but was
            """,
            StringCompareShould.IgnoreLineEndings);
    }

    [Fact]
    public void ADictionaryThatKeepsAnOrderComparedByItsValuesIsShownByThem()
    {
        IEnumerable<int> actual = new OrderedValueEnumeratingDictionary { ["a"] = 1 };

        ShouldShow("[1]", () => actual.ShouldBe([2]));
        MessageOf(() => actual.ShouldBe([2], ignoreOrder: true)).ShouldNotContain("=>");
        MessageOf(() => actual.ShouldNotBe([1], ignoreOrder: true)).ShouldBe(
            """
            actual
                should not be (ignoring order)
            [1]
                but was
            """,
            StringCompareShould.IgnoreLineEndings);
    }

    [Fact]
    public void ADictionaryOfStringsComparedByItsValuesIsShownByThem()
    {
        IEnumerable<string> actual = new OrderedValueEnumeratingDictionary<string> { ["a"] = "x" };

        ShouldShow("""["x"]""", () => actual.ShouldBe(["y"]));
        ShouldShow("""["x"]""", () => actual.ShouldBe(["y"], Case.Insensitive));
    }

    [Fact]
    public void ADictionaryOfNumbersComparedByItsValuesWithinAToleranceIsShownByThem()
    {
        IEnumerable<double> actual = new OrderedValueEnumeratingDictionary<double> { ["a"] = 1 };

        ShouldShow("[1d]", () => actual.ShouldBe([2], 0.1));
    }

    [Fact]
    public void ADictionaryIsShownByItsEntriesAgainstAValueThatIsNotASequence()
    {
        object actual = new ValueEnumeratingDictionary<int> { ["a"] = 1 };

        MessageOf(() => actual.ShouldBe(1)).ShouldContain("""[["a" => 1]]""");
    }

    [Fact]
    public void EveryEnumeratorOfADictionaryIsDisposed()
    {
        var actual = new EnumeratorCountingDictionary("a");
        var same = new EnumeratorCountingDictionary("a");
        var other = new EnumeratorCountingDictionary("b");

        actual.ShouldBe(same);
        ((IReadOnlyDictionary<string, int>)actual).ShouldBe(same);
        Should.Throw<ShouldAssertException>(() => actual.ShouldBe(other));
        Should.Throw<ShouldAssertException>(() => ((IReadOnlyDictionary<string, int>)actual).ShouldBe(other));

        foreach (var dictionary in new[] { actual, same, other })
        {
            dictionary.Opened.ShouldBeGreaterThan(0);
            dictionary.Disposed.ShouldBe(dictionary.Opened);
        }
    }

    [Fact]
    public void ACustomAssertionShowsADictionaryComparedByItsValuesByThem()
    {
        object dictionary = new ValueEnumeratingDictionary<int> { ["a"] = 1 };

        new ExpectedActualShouldlyMessage(new[] { 1 }, dictionary, null, "ShouldNotBe", "actual").ToString().ShouldBe(
            """
            actual
                should not be
            [1]
                but was
            """,
            StringCompareShould.IgnoreLineEndings);
        new ExpectedActualShouldlyMessage(dictionary, new[] { 1 }, null, "ShouldNotBe", "actual").ToString().ShouldNotContain("=>");
        new ExpectedActualShouldlyMessage(new[] { 2 }, dictionary, null, "ShouldBe", "actual").ToString().ShouldNotContain("=>");
    }

    [Fact]
    public void ACustomAssertionShowsADictionaryByItsEntriesAgainstAnotherDictionaryOrASingleValue()
    {
        object dictionary = new ValueEnumeratingDictionary<int> { ["a"] = 1 };

        new ExpectedActualShouldlyMessage(new ValueEnumeratingDictionary<int> { ["b"] = 1 }, dictionary, null, "ShouldBe", "actual")
            .ToString().ShouldContain("""[["a" => 1]]""");
        new ExpectedActualShouldlyMessage(1, dictionary, null, "ShouldBe", "actual").ToString().ShouldContain("""[["a" => 1]]""");
        new ExpectedActualShouldlyMessage("a", dictionary, null, "ShouldBe", "actual").ToString().ShouldContain("""[["a" => 1]]""");
    }

    [Fact]
    public void ASequenceOfTwoTypesIsShownByTheItemsCompared()
    {
        IEnumerable<string> actual = new NumbersAndNames(1);
        IEnumerable<string> expected = new NumbersAndNames(2);
        IEnumerable<string> same = new NumbersAndNames(1);

        ShouldShow("""["#1"]""", () => actual.ShouldBe(expected));
        ShouldShow("""["#2"]""", () => actual.ShouldBe(expected));
        ShouldShow("""["#1"]""", () => actual.ShouldNotBe(same));
        ShouldShow("""["#1"]""", () => actual.ShouldNotBe(same, ignoreOrder: true));
    }

    // Neither is told apart by its keys, which weren't compared.
    [Fact]
    public void TwoDictionariesThatKeepAnOrderComparedByTheirValuesAreShownByThem()
    {
        IEnumerable<int> actual = new OrderedValueEnumeratingDictionary { ["a"] = 1, ["b"] = 2 };
        IEnumerable<int> expected = new OrderedValueEnumeratingDictionary { ["c"] = 2, ["d"] = 1 };

        ShouldShow("[1, 2]", () => actual.ShouldBe(expected));
        ShouldShow("[2, 1]", () => actual.ShouldBe(expected));
    }

    // The value stands in for the subject when there is no source text, as in a language other than C#.
    [Fact]
    public void ADictionaryComparedByItsValuesIsShownByThemWithoutSourceText()
    {
        using var _ = ShouldlyConfiguration.DisableSourceInErrors();
        object actual = new ValueEnumeratingDictionary<int> { ["a"] = 1 };
        object same = new[] { 1 };
        object other = new[] { 2 };

        MessageOf(() => actual.ShouldBe(other, actualExpression: null)).ShouldBe(
            """
            [1]
                should be
            [2]
                but was not
                difference
            2 is missing
            1 is not expected
            """,
            StringCompareShould.IgnoreLineEndings);
        MessageOf(() => actual.ShouldNotBe(same, actualExpression: null)).ShouldBe(
            """
            [1]
                should not be
            [1]
                but was
            """,
            StringCompareShould.IgnoreLineEndings);
    }

    [Fact]
    public void ADictionaryThatKeepsAnOrderComparedByItsValuesIsShownByThemWithoutSourceText()
    {
        using var _ = ShouldlyConfiguration.DisableSourceInErrors();
        IEnumerable<int> numbers = new OrderedValueEnumeratingDictionary { ["a"] = 1 };
        IEnumerable<string> strings = new OrderedValueEnumeratingDictionary<string> { ["a"] = "x" };
        IEnumerable<double> doubles = new OrderedValueEnumeratingDictionary<double> { ["a"] = 1 };

        ShouldShow("[1]", () => numbers.ShouldBe([2], ignoreOrder: true, actualExpression: null));
        ShouldShow("[1]", () => numbers.ShouldNotBe([1], ignoreOrder: true, actualExpression: null));
        ShouldShow("""["x"]""", () => strings.ShouldBe(["y"], Case.Sensitive, actualExpression: null));
        ShouldShow("[1d]", () => doubles.ShouldBe([2], 0.1, actualExpression: null));
    }

    [Fact]
    public void AStringComparedAsItsCharactersIsShownAsAString()
    {
        IEnumerable<char> actual = "ab";

        ShouldShow("\"ab\"", () => actual.ShouldBe("cd"));
    }

    // On a line of its own, as a value is, rather than in the difference, which marks the items that differ.
    private static void ShouldShow(string value, Action assertion)
    {
        var message = MessageOf(assertion);
        message.Split('\n').Select(line => line.TrimEnd('\r')).ShouldContain(value);
        message.ShouldNotContain("=>");
    }

    private static string MessageOf(Action assertion) =>
        Should.Throw<ShouldAssertException>(assertion).Message;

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
    private class OrderedValueEnumeratingDictionary<T> : IReadOnlyDictionary<string, T>, IReadOnlyList<T>
    {
        private readonly List<KeyValuePair<string, T>> _entries = [];

        public T this[string key]
        {
            get => _entries.Single(entry => entry.Key == key).Value;
            set => _entries.Add(new(key, value));
        }

        public T this[int index] => _entries[index].Value;
        public IEnumerable<string> Keys => _entries.Select(entry => entry.Key);
        public IEnumerable<T> Values => _entries.Select(entry => entry.Value);
        public int Count => _entries.Count;
        public bool ContainsKey(string key) => Keys.Contains(key);
        public bool TryGetValue(string key, out T value) => throw new NotSupportedException();
        public IEnumerator<T> GetEnumerator() => Values.GetEnumerator();
        IEnumerator<KeyValuePair<string, T>> IEnumerable<KeyValuePair<string, T>>.GetEnumerator() => _entries.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class OrderedValueEnumeratingDictionary : OrderedValueEnumeratingDictionary<int>;

    /// <summary>A dictionary that counts the enumerators of its entries it has given out, and those disposed.</summary>
    private sealed class EnumeratorCountingDictionary(string key) : IReadOnlyDictionary<string, int>
    {
        public int Opened { get; private set; }
        public int Disposed { get; private set; }

        public int this[string other] => 1;
        public IEnumerable<string> Keys => [key];
        public IEnumerable<int> Values => [1];
        public int Count => 1;
        public bool ContainsKey(string other) => other == key;
        public bool TryGetValue(string other, out int value) => throw new NotSupportedException();

        public IEnumerator<KeyValuePair<string, int>> GetEnumerator()
        {
            Opened++;
            return new Enumerator(this, key);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private sealed class Enumerator(EnumeratorCountingDictionary owner, string key) : IEnumerator<KeyValuePair<string, int>>
        {
            private bool _started;
            private bool _disposed;

            public KeyValuePair<string, int> Current => new(key, 1);
            object IEnumerator.Current => Current;
            public bool MoveNext() => !_started && (_started = true);
            public void Reset() => throw new NotSupportedException();

            public void Dispose()
            {
                if (_disposed)
                    return;

                _disposed = true;
                owner.Disposed++;
            }
        }
    }
}
