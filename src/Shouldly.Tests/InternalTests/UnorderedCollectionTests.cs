using System.Collections;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.Specialized;
using Shouldly.Equivalency;
using Shouldly.Internals;

namespace Shouldly.Tests.InternalTests;

/// <summary>
/// .NET's own sets and sorted collections are known by type, not only by the interfaces reflection finds on them: in
/// a trimmed or NativeAOT app an interface nothing else asked of a type can be gone, and a <c>HashSet&lt;T&gt;</c>
/// would be compared in order. A test can't remove the interfaces, so these hold the lists of types to account.
/// </summary>
public class UnorderedCollectionTests
{
    public static TheoryData<Type> Sets =>
    [
        typeof(HashSet<int>),
        typeof(SortedSet<int>),
        typeof(ImmutableHashSet<int>),
        typeof(ImmutableSortedSet<int>),
        new[] { 1 }.ToFrozenSet().GetType(),
        typeof(DerivedSet)
    ];

    public static TheoryData<Type> KeepAnOrder =>
    [
        typeof(SortedSet<int>),
        typeof(SortedDictionary<string, int>),
        typeof(SortedList<string, int>),
        typeof(System.Collections.SortedList),
        typeof(System.Collections.Specialized.OrderedDictionary),
#if NET9_0_OR_GREATER
        typeof(OrderedDictionary<string, int>),
#endif
        typeof(ImmutableSortedSet<int>),
        typeof(ImmutableSortedDictionary<string, int>),
        typeof(DerivedSortedSet),
        typeof(CustomOrderedDictionary)
    ];

    public static TheoryData<Type> KeepNoOrder =>
    [
        typeof(HashSet<int>),
        typeof(Dictionary<string, int>),
        typeof(System.Collections.Hashtable),
        typeof(ImmutableHashSet<int>),
        typeof(ImmutableDictionary<string, int>),
        new[] { 1 }.ToFrozenSet().GetType(),
        typeof(System.Collections.Concurrent.ConcurrentDictionary<string, int>),
        typeof(System.Text.Json.Nodes.JsonObject),
        typeof(DerivedSet)
    ];

    [Theory]
    [MemberData(nameof(Sets))]
    public void KnowsDotNetsSetsByType(Type type) =>
        UnorderedCollection.IsKnownSet(type).ShouldBeTrue();

    [Theory]
    [MemberData(nameof(KeepAnOrder))]
    public void ASortedOrOrderedCollectionKeepsAnOrder(Type type) =>
        UnorderedCollection.KeepsAnOrder(type).ShouldBeTrue();

    [Theory]
    [MemberData(nameof(KeepNoOrder))]
    public void AHashBasedCollectionKeepsNoOrder(Type type) =>
        UnorderedCollection.KeepsAnOrder(type).ShouldBeFalse();

    // Equality needn't be transitive. Here 1.01 equals both 1.0 and 1.02, so taking the first equal item for it
    // can leave 1.03 with none, depending on the order the items come in.
    [Theory]
    [InlineData(new[] { 1.01, 1.03 }, new[] { 1.02, 1.0 })]
    [InlineData(new[] { 1.01, 1.03 }, new[] { 1.0, 1.02 })]
    [InlineData(new[] { 1.03, 1.01 }, new[] { 1.02, 1.0 })]
    [InlineData(new[] { 1.03, 1.01 }, new[] { 1.0, 1.02 })]
    [InlineData(new[] { 1.0, 1.01, 1.02, 1.03 }, new[] { 1.01, 1.02, 1.03, 1.04 })]
    [InlineData(new[] { 1.04, 1.03, 1.02, 1.01 }, new[] { 1.0, 1.01, 1.02, 1.03 })]
    public void PairsItemsWheneverThereIsAPairing(double[] actual, double[] expected) =>
        UnorderedCollection.MatchOneForOne(actual, expected, Within(0.015)).ShouldBeTrue();

    [Theory]
    [InlineData(new[] { 1.0, 1.01, 1.02 }, new[] { 1.01, 1.02, 1.5 })]
    [InlineData(new[] { 1.0, 1.0, 2.0 }, new[] { 1.0, 2.0, 2.0 })]
    [InlineData(new[] { 1.0, 2.0 }, new[] { 1.0 })]
    [InlineData(new[] { 1.0 }, new[] { 1.0, 2.0 })]
    [InlineData(new[] { 1.0, 1.0 }, new[] { 1.0, 1.0, 1.0 })]
    public void DoesNotPairItemsWhenThereIsNoPairing(double[] actual, double[] expected) =>
        UnorderedCollection.MatchOneForOne(actual, expected, Within(0.015)).ShouldBeFalse();

    // Every pairing but the last has to move along by one, which mustn't cost a stack frame apiece.
    [Fact]
    public void PairsALongChainOfItemsThatEachEqualTheNext()
    {
        var actual = Enumerable.Range(1, 5000).Select(number => number * 0.01).ToList();
        var shifted = Enumerable.Range(2, 4999).Select(number => number * 0.01).Append(0.0).ToList();

        UnorderedCollection.MatchOneForOne(actual, shifted, Within(0.015)).ShouldBeTrue();
        UnorderedCollection.MatchOneForOne(actual, [.. shifted.Take(4999), -5.0], Within(0.015)).ShouldBeFalse();
    }

    // Most items here have a partner that is free, and a few have to take one from an earlier item.
    [Fact]
    public void PairsManyItemsThatComeInADifferentOrder()
    {
        var actual = Enumerable.Range(0, 2000).Select(number => number * 0.01).ToList();
        var expected = actual.Select(number => number + 0.01).Reverse().ToList();

        UnorderedCollection.MatchOneForOne(actual, expected, Within(0.015)).ShouldBeTrue();
    }

    [Fact]
    public void ReadsNeitherSequenceMoreThanOneItemPastTheEndOfTheOther()
    {
        var read = 0;

        UnorderedCollection.MatchOneForOne(Naturals(), [1.0, 2.0, 0.0], Within(0.015)).ShouldBeFalse();
        read.ShouldBe(4);

        read = 0;
        UnorderedCollection.MatchOneForOne([1.0, 2.0, 0.0], Naturals(), Within(0.015)).ShouldBeFalse();
        read.ShouldBe(4);

        IEnumerable<double> Naturals()
        {
            for (var number = 0; ; number++)
            {
                read++;
                yield return number;
            }
        }
    }

    [Fact]
    public void ReadsBothSequencesWhenTheyHoldTheSameNumberOfItems()
    {
        UnorderedCollection.TryReadBoth(Lazily(1, 2, 3), Lazily(4, 5, 6), out var actual, out var expected).ShouldBeTrue();

        actual.ShouldBe([1, 2, 3]);
        expected.ShouldBe([4, 5, 6]);

        UnorderedCollection.TryReadBoth(Lazily(1, 2), Lazily(4, 5, 6), out _, out _).ShouldBeFalse();
        UnorderedCollection.TryReadBoth(Lazily(1, 2, 3), Lazily(4, 5), out _, out _).ShouldBeFalse();
        UnorderedCollection.TryReadBoth(Lazily(), Lazily(), out actual, out expected).ShouldBeTrue();
        actual.ShouldBeEmpty();
        expected.ShouldBeEmpty();

        static IEnumerable<int> Lazily(params int[] items) => items.Select(item => item);
    }

    // What a failure message reports. 1.01 equals both 1.0 and 1.02, and only pairing it with 1.0 leaves 1.02 for 1.03.
    [Theory]
    [InlineData(new[] { 1.01, 1.03, 5.0 }, new[] { 1.02, 1.0, 6.0 }, new[] { 5.0 }, new[] { 6.0 })]
    [InlineData(new[] { 5.0, 1.03, 1.01 }, new[] { 1.0, 6.0, 1.02 }, new[] { 5.0 }, new[] { 6.0 })]
    [InlineData(new[] { 1.0, 1.0, 2.0 }, new[] { 1.0, 2.0, 2.0 }, new[] { 1.0 }, new[] { 2.0 })]
    [InlineData(new[] { 1.0, 2.0, 3.0 }, new[] { 2.0 }, new[] { 1.0, 3.0 }, new double[0])]
    [InlineData(new[] { 2.0 }, new[] { 1.0, 2.0, 3.0 }, new double[0], new[] { 1.0, 3.0 })]
    [InlineData(new[] { 1.0, 2.0 }, new[] { 2.0, 1.0 }, new double[0], new double[0])]
    [InlineData(new double[0], new double[0], new double[0], new double[0])]
    public void LeavesUnpairedOnlyTheItemsNoPairingHasAPartnerFor(double[] actual, double[] expected, double[] onlyInActual, double[] onlyInExpected)
    {
        var unpaired = UnorderedCollection.Unpaired(actual, [.. expected], Within(0.015));

        unpaired.Actual.ShouldBe(onlyInActual);
        unpaired.Expected.ShouldBe(onlyInExpected);
    }

    private static Func<double, double, bool> Within(double tolerance) =>
        (actual, expected) => Math.Abs(actual - expected) <= tolerance;

    [Fact]
    public void RecognizesCustomIReadOnlySetAsASet()
    {
        UnorderedCollection.KindOf(new CustomReadOnlySet<int>([1, 2])).ShouldBe(UnorderedCollection.Kind.Set);
        ReflectionShapeProvider.Instance.GetShape(typeof(CustomReadOnlySet<int>)).Kind.ShouldBe(EquivalencyNodeKind.Set);
    }

    private sealed class DerivedSet : HashSet<int>;

    private sealed class DerivedSortedSet : SortedSet<int>;

    private sealed class CustomOrderedDictionary : IOrderedDictionary
    {
        private readonly OrderedDictionary _inner = new();
        public object? this[int index] { get => _inner[index]; set => _inner[index] = value; }
        public object? this[object key] { get => _inner[key]; set => _inner[key] = value; }
        public ICollection Keys => _inner.Keys;
        public ICollection Values => _inner.Values;
        public bool IsReadOnly => _inner.IsReadOnly;
        public bool IsFixedSize => false;
        public int Count => _inner.Count;
        public object SyncRoot => ((ICollection)_inner).SyncRoot;
        public bool IsSynchronized => ((ICollection)_inner).IsSynchronized;
        public void Add(object key, object? value) => _inner.Add(key, value);
        public void Clear() => _inner.Clear();
        public bool Contains(object key) => _inner.Contains(key);
        public void CopyTo(Array array, int index) => _inner.CopyTo(array, index);
        public IDictionaryEnumerator GetEnumerator() => _inner.GetEnumerator();
        public void Insert(int index, object key, object? value) => _inner.Insert(index, key, value);
        public void Remove(object key) => _inner.Remove(key);
        public void RemoveAt(int index) => _inner.RemoveAt(index);
        IEnumerator IEnumerable.GetEnumerator() => _inner.GetEnumerator();
    }

    private sealed class CustomReadOnlySet<T>(IEnumerable<T> items) : IReadOnlySet<T>
    {
        private readonly HashSet<T> _set = [.. items];
        public int Count => _set.Count;
        public bool Contains(T item) => _set.Contains(item);
        public IEnumerator<T> GetEnumerator() => _set.GetEnumerator();
        public bool IsProperSubsetOf(IEnumerable<T> other) => _set.IsProperSubsetOf(other);
        public bool IsProperSupersetOf(IEnumerable<T> other) => _set.IsProperSupersetOf(other);
        public bool IsSubsetOf(IEnumerable<T> other) => _set.IsSubsetOf(other);
        public bool IsSupersetOf(IEnumerable<T> other) => _set.IsSupersetOf(other);
        public bool Overlaps(IEnumerable<T> other) => _set.Overlaps(other);
        public bool SetEquals(IEnumerable<T> other) => _set.SetEquals(other);
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
