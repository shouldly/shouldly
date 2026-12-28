using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Specialized;
using Shouldly.Internals;

namespace Shouldly;

static class TypeExtensions
{
    private static readonly ConcurrentDictionary<Type, Func<object, IEnumerable>?> NonEnumerableAccessors = new();

    public static bool IsMemoryOrSequence(Type type) =>
        type.IsGenericType &&
        type.GetGenericTypeDefinition() is var def &&
        (def == typeof(Memory<>) || def == typeof(ReadOnlyMemory<>) || def == typeof(ReadOnlySequence<>));

    /// <summary>
    /// The items a value is compared and shown by, when it is a collection: what it enumerates, except that a
    /// <see cref="NameValueCollection"/>, which enumerates only its keys, gives its entries.
    /// </summary>
    public static bool TryGetEnumerable(this object obj, [NotNullWhen(true)] out IEnumerable? enumerable)
    {
        if (obj is NameValueCollection collection)
        {
            enumerable = NameValueEntries.Of(collection);
            return true;
        }

        if (obj is IEnumerable sequence)
        {
            enumerable = sequence;
            return true;
        }

        if (GetNonEnumerableElementsAccessor(obj.GetType()) is { } getElements)
        {
            enumerable = getElements(obj);
            return true;
        }

        enumerable = null;
        return false;
    }

    public static Func<object, IEnumerable>? GetNonEnumerableElementsAccessor(Type type) =>
        IsMemoryOrSequence(type)
            ? NonEnumerableAccessors.GetOrAdd(type, static t => CreateNonEnumerableAccessor(t))
            : null;

    // Memory<T>, ReadOnlyMemory<T> and ReadOnlySequence<T> don't implement IEnumerable, so the boxed value
    // can't be enumerated directly. We invoke their public members via reflection on the already-closed generic
    // type — no MakeGenericMethod or MakeGenericType is needed, so this path is safe under native AOT.
    // Without these, NativeAOT drops the metadata and GetMethod/GetProperty finds nothing, so memories and
    // sequences would be compared by their wrapper identity and formatted by type name instead of their contents.
#if NET5_0_OR_GREATER
    [DynamicDependency(nameof(Memory<int>.ToArray), typeof(Memory<>))]
    [DynamicDependency(nameof(ReadOnlyMemory<int>.ToArray), typeof(ReadOnlyMemory<>))]
    [DynamicDependency(nameof(ReadOnlySequence<int>.Start), typeof(ReadOnlySequence<>))]
    [DynamicDependency(nameof(ReadOnlySequence<int>.TryGet), typeof(ReadOnlySequence<>))]
#endif
    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Memory<T>.ToArray, ReadOnlyMemory<T>.ToArray, ReadOnlySequence<T>.Start and ReadOnlySequence<T>.TryGet are rooted by the DynamicDependency attributes above.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "ReadOnlyMemory<T>.ToArray is rooted by the DynamicDependency attribute above.")]
    private static Func<object, IEnumerable>? CreateNonEnumerableAccessor(Type type)
    {
        var def = type.GetGenericTypeDefinition();
        if (def == typeof(Memory<>) || def == typeof(ReadOnlyMemory<>))
        {
            var toArray = type.GetMethod("ToArray", BindingFlags.Public | BindingFlags.Instance, binder: null, types: Type.EmptyTypes, modifiers: null);
            return toArray is null ? null : obj => (Array)toArray.Invoke(obj, null)!;
        }

        if (def == typeof(ReadOnlySequence<>))
        {
            var startProperty = type.GetProperty(nameof(ReadOnlySequence<int>.Start), BindingFlags.Public | BindingFlags.Instance);
            var tryGetMethod = type.GetMethod(nameof(ReadOnlySequence<int>.TryGet), BindingFlags.Public | BindingFlags.Instance);
            var segmentType = tryGetMethod?.GetParameters() is { Length: 3 } parameters
                ? parameters[1].ParameterType.GetElementType()
                : null;
            var segmentToArray = segmentType?.GetMethod("ToArray", BindingFlags.Public | BindingFlags.Instance, binder: null, types: Type.EmptyTypes, modifiers: null);

            if (startProperty is not null && tryGetMethod is not null && segmentToArray is not null)
                return obj => EnumerateReadOnlySequence(obj, startProperty, tryGetMethod, segmentToArray);
        }

        return null;
    }

    private static IEnumerable EnumerateReadOnlySequence(object sequence, PropertyInfo startProperty, MethodInfo tryGetMethod, MethodInfo segmentToArray)
    {
        var args = new object?[] { startProperty.GetValue(sequence), null, true };
        while ((bool)tryGetMethod.Invoke(sequence, args)!)
        {
            var segment = args[1]!;
            var array = (Array)segmentToArray.Invoke(segment, null)!;
            foreach (var item in array)
                yield return item;
        }
    }
}
