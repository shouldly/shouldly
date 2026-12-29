using System.Collections;

namespace Shouldly.Tests.TestHelpers;

/// <summary>
/// The shape of MSBuild's <c>PropertyDictionary&lt;T&gt;</c>: an <c>IDictionary&lt;string, T&gt;</c> that is also an
/// <c>IEnumerable&lt;T&gt;</c> of its values, which is what its non-generic <c>IEnumerable</c> enumerates.
/// </summary>
public sealed class ValueEnumeratingDictionary<T> : IDictionary<string, T>, IEnumerable<T>
{
    private readonly Dictionary<string, T> _inner = [];

    private ICollection<KeyValuePair<string, T>> Entries => _inner;

    public T this[string key] { get => _inner[key]; set => _inner[key] = value; }
    public ICollection<string> Keys => _inner.Keys;
    public ICollection<T> Values => _inner.Values;
    public int Count => _inner.Count;
    public bool IsReadOnly => false;
    public void Add(string key, T value) => _inner.Add(key, value);
    public void Add(KeyValuePair<string, T> item) => Entries.Add(item);
    public void Clear() => _inner.Clear();
    public bool Contains(KeyValuePair<string, T> item) => Entries.Contains(item);
    public bool ContainsKey(string key) => _inner.ContainsKey(key);
    public void CopyTo(KeyValuePair<string, T>[] array, int arrayIndex) => Entries.CopyTo(array, arrayIndex);
    public bool Remove(string key) => _inner.Remove(key);
    public bool Remove(KeyValuePair<string, T> item) => Entries.Remove(item);
    public bool TryGetValue(string key, out T value) => _inner.TryGetValue(key, out value!);
    public IEnumerator<T> GetEnumerator() => _inner.Values.GetEnumerator();
    IEnumerator<KeyValuePair<string, T>> IEnumerable<KeyValuePair<string, T>>.GetEnumerator() => _inner.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
