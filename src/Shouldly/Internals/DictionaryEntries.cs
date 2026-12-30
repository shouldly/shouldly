using System.Collections.Concurrent;
using Shouldly.Equivalency;

namespace Shouldly.Internals;

/// <summary>
/// Reads a dictionary as its entries, whatever its non-generic <see cref="IEnumerable"/> enumerates. That can be
/// something else, when the dictionary implements another <see cref="IEnumerable{T}"/> too: MSBuild's
/// <c>PropertyDictionary&lt;T&gt;</c> enumerates its values, and <c>GroupCollection</c> its groups (issue #1537).
/// </summary>
static class DictionaryEntries
{
    private static readonly ConcurrentDictionary<Type, Func<object, IEnumerable>?> Readers = new();

    /// <summary>
    /// The entries of <paramref name="collection"/>, each a <see cref="KeyValuePair{TKey, TValue}"/> or a
    /// <see cref="DictionaryEntry"/>, when it is a dictionary, and otherwise <paramref name="collection"/> itself.
    /// </summary>
    public static IEnumerable Of(IEnumerable collection) =>
        UnorderedCollection.KindOf(collection) == UnorderedCollection.Kind.Dictionary &&
        Readers.GetOrAdd(collection.GetType(), static type => CreateReader(type)) is { } read
            ? read(collection)
            : collection;

    // Null when the dictionary is to be read as it enumerates itself. The interface is one the type implements, so it is
    // already constructed, and no MakeGenericType is needed.
#if NET5_0_OR_GREATER
    [DynamicDependency(nameof(IEnumerable<int>.GetEnumerator), typeof(IEnumerable<>))]
    [DynamicDependency(nameof(IEnumerator<int>.Current), typeof(IEnumerator<>))]
#endif
    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the interfaces of a type that has a live instance. If trimming removed the one that enumerates its entries, the dictionary is read as it enumerates itself. IEnumerable<T>.GetEnumerator is rooted by the DynamicDependency attribute above.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "IEnumerable<T>.GetEnumerator and IEnumerator<T>.Current are rooted by the DynamicDependency attributes above.")]
    private static Func<object, IEnumerable>? CreateReader(Type type)
    {
        // .NET's own enumerate their entries, so reading them needs no reflection.
        var isNonGeneric = typeof(IDictionary).IsAssignableFrom(type);
        if (isNonGeneric && FrameworkTypes.ShipsWithDotNet(type))
            return null;

        var interfaces = Array.FindAll(type.GetInterfaces(), @interface => @interface.IsGenericType);
        var dictionary = Find(typeof(IDictionary<,>)) ?? Find(typeof(IReadOnlyDictionary<,>));
        if (dictionary is null)
            return isNonGeneric ? static value => Read(() => ((IDictionary)value).GetEnumerator(), static entries => entries.Current) : null;

        var getEnumerator = Array.Find(interfaces, EnumeratesItsEntries)?.GetMethod(nameof(IEnumerable<int>.GetEnumerator));
        var current = getEnumerator?.ReturnType.GetProperty(nameof(IEnumerator<int>.Current));
        return getEnumerator is not null && current is not null
            ? value => Read(() => (IEnumerator)getEnumerator.Invoke(value, null)!, current.GetValue)
            : null;

        Type? Find(Type definition) =>
            Array.Find(interfaces, @interface => @interface.GetGenericTypeDefinition() == definition);

        bool EnumeratesItsEntries(Type @interface) =>
            @interface.GetGenericTypeDefinition() == typeof(IEnumerable<>) &&
            @interface.GenericTypeArguments[0] is { IsGenericType: true } item &&
            item.GetGenericTypeDefinition() == typeof(KeyValuePair<,>) &&
            item.GenericTypeArguments.SequenceEqual(dictionary.GenericTypeArguments);
    }

    // The entry is read by the interface's own Current: one enumerator can implement IEnumerator<T> twice too, as
    // GroupCollection's does, and its non-generic Current returns only one of them. The enumerator is opened here, so
    // that entries nothing goes on to read leave none open.
    private static IEnumerable Read(Func<IEnumerator> open, Func<IEnumerator, object?> current)
    {
        var entries = open();
        try
        {
            while (entries.MoveNext())
                yield return current(entries);
        }
        finally
        {
            (entries as IDisposable)?.Dispose();
        }
    }
}
