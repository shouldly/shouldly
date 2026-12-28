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
}
