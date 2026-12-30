using System.Collections;
using Shouldly;

/// <summary>
/// Collections that only their interfaces say are dictionaries and sets, one interface each. Nothing here may use one of
/// those interfaces in any other way: that alone would keep it, on every type.
/// </summary>
internal static class Collections
{
    public static void Test(Action<string, Action> passes, Action<string, string, Action> fails)
    {
        fails("the key of an IDictionary", "\"b\"", () => new OnlyIDictionary("a").ShouldBe(new OnlyIDictionary("b")));
        fails("the key of an IReadOnlyDictionary", "\"b\"", () => new OnlyIReadOnlyDictionary("a").ShouldBe(new OnlyIReadOnlyDictionary("b")));
        passes("the order of an ISet", () => new OnlyISet(1, 2).ShouldBe(new OnlyISet(2, 1)));
        passes("the order of an IReadOnlySet", () => new OnlyIReadOnlySet(1, 2).ShouldBe(new OnlyIReadOnlySet(2, 1)));
        passes("the order of an ISet in an object", () => new object[] { new OnlyISet(1, 2) }.ShouldBe(new object[] { new OnlyISet(2, 1) }));
        fails("the order of an ISet that is an IList", "[2, 1]", () => new ISetAndIList(1, 2).ShouldBe(new ISetAndIList(2, 1)));
        fails("the order of an ISet that is an IReadOnlyList", "[2, 1]", () => new ISetAndIReadOnlyList(1, 2).ShouldBe(new ISetAndIReadOnlyList(2, 1)));
    }

    // Both dictionaries enumerate their values, so their keys are only compared if they are known to be dictionaries.
    private class OnlyIDictionary(string key) : IDictionary<string, int>, IEnumerable<int>
    {
        public int this[string key] { get => 1; set => throw new NotSupportedException(); }
        public ICollection<string> Keys => [key];
        public ICollection<int> Values => [1];
        public int Count => 1;
        public bool IsReadOnly => true;
        public bool ContainsKey(string other) => other == key;
        public bool TryGetValue(string other, out int value) => (value = 1) == 1 && other == key;
        public bool Contains(KeyValuePair<string, int> item) => item.Key == key;
        public void CopyTo(KeyValuePair<string, int>[] array, int arrayIndex) => array[arrayIndex] = new(key, 1);
        public void Add(string other, int value) => throw new NotSupportedException();
        public void Add(KeyValuePair<string, int> item) => throw new NotSupportedException();
        public bool Remove(string other) => throw new NotSupportedException();
        public bool Remove(KeyValuePair<string, int> item) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public IEnumerator<int> GetEnumerator() => Values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        IEnumerator<KeyValuePair<string, int>> IEnumerable<KeyValuePair<string, int>>.GetEnumerator()
        {
            yield return new(key, 1);
        }
    }

    private class OnlyIReadOnlyDictionary(string key) : IReadOnlyDictionary<string, int>, IEnumerable<int>
    {
        public int this[string key] => 1;
        public IEnumerable<string> Keys => [key];
        public IEnumerable<int> Values => [1];
        public int Count => 1;
        public bool ContainsKey(string other) => other == key;
        public bool TryGetValue(string other, out int value) => (value = 1) == 1 && other == key;
        public IEnumerator<int> GetEnumerator() => Values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        IEnumerator<KeyValuePair<string, int>> IEnumerable<KeyValuePair<string, int>>.GetEnumerator()
        {
            yield return new(key, 1);
        }
    }

    private class OnlyISet(params int[] items) : ISet<int>
    {
        public int Count => items.Length;
        public bool IsReadOnly => true;
        public bool Contains(int item) => Array.IndexOf(items, item) >= 0;
        public void CopyTo(int[] array, int arrayIndex) => items.CopyTo(array, arrayIndex);
        public bool Add(int item) => throw new NotSupportedException();
        void ICollection<int>.Add(int item) => throw new NotSupportedException();
        public bool Remove(int item) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public void ExceptWith(IEnumerable<int> other) => throw new NotSupportedException();
        public void IntersectWith(IEnumerable<int> other) => throw new NotSupportedException();
        public void SymmetricExceptWith(IEnumerable<int> other) => throw new NotSupportedException();
        public void UnionWith(IEnumerable<int> other) => throw new NotSupportedException();
        public bool IsProperSubsetOf(IEnumerable<int> other) => throw new NotSupportedException();
        public bool IsProperSupersetOf(IEnumerable<int> other) => throw new NotSupportedException();
        public bool IsSubsetOf(IEnumerable<int> other) => throw new NotSupportedException();
        public bool IsSupersetOf(IEnumerable<int> other) => throw new NotSupportedException();
        public bool Overlaps(IEnumerable<int> other) => throw new NotSupportedException();
        public bool SetEquals(IEnumerable<int> other) => throw new NotSupportedException();
        public IEnumerator<int> GetEnumerator() => items.AsEnumerable().GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private class OnlyIReadOnlySet(params int[] items) : IReadOnlySet<int>
    {
        public int Count => items.Length;
        public bool Contains(int item) => Array.IndexOf(items, item) >= 0;
        public bool IsProperSubsetOf(IEnumerable<int> other) => throw new NotSupportedException();
        public bool IsProperSupersetOf(IEnumerable<int> other) => throw new NotSupportedException();
        public bool IsSubsetOf(IEnumerable<int> other) => throw new NotSupportedException();
        public bool IsSupersetOf(IEnumerable<int> other) => throw new NotSupportedException();
        public bool Overlaps(IEnumerable<int> other) => throw new NotSupportedException();
        public bool SetEquals(IEnumerable<int> other) => throw new NotSupportedException();
        public IEnumerator<int> GetEnumerator() => items.AsEnumerable().GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    // Can be indexed by position, so their order is part of what they are.
    private class ISetAndIList(params int[] items) : OnlyISet(items), IList<int>
    {
        private readonly int[] _items = items;

        public int this[int index] { get => _items[index]; set => throw new NotSupportedException(); }
        public int IndexOf(int item) => Array.IndexOf(_items, item);
        public void Insert(int index, int item) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
    }

    private class ISetAndIReadOnlyList(params int[] items) : OnlyISet(items), IReadOnlyList<int>
    {
        private readonly int[] _items = items;

        public int this[int index] => _items[index];
    }
}
