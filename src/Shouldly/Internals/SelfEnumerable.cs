using System.Collections.Concurrent;
using Shouldly.Equivalency;

namespace Shouldly.Internals;

/// <summary>
/// A value whose type enumerates its own kind: the element type of its <see cref="IEnumerable{T}"/> is assignable to
/// or from the type itself, as a tree node that enumerates its children is. Comparing two such values by their items
/// alone would leave the value's own state out, so its own equality is consulted as well (see
/// <see cref="EqualityStepKind.SelfEnumerable"/>). Ordinary collections, such as lists, arrays and dictionaries, don't
/// enumerate their own kind and are compared by their items alone.
/// </summary>
static class SelfEnumerable
{
    private static readonly ConcurrentDictionary<Type, Type?> OwnKindInterfaces = new();
    private static readonly ConcurrentDictionary<Type, Func<object, IEnumerable>> Readers = new();

    // The pairs whose comparison is under way on this thread, so a value that reaches itself through its items doesn't
    // recurse without end. A pair already being compared is taken as equal so far, as equality of cyclic graphs is.
    [ThreadStatic]
    private static List<(object Expected, object Actual)>? s_comparing;

    /// <summary>
    /// Whether either value's type enumerates its own kind, one being a type that enumerates its own kind and the
    /// other an ordinary collection.
    /// </summary>
    public static bool EitherEnumeratesItsOwnKind(object expected, object actual) =>
        EnumeratesItsOwnKind(expected) || EnumeratesItsOwnKind(actual);

    /// <summary>
    /// Whether <paramref name="value"/>'s type implements an <see cref="IEnumerable{T}"/> whose element type is
    /// assignable to or from the type itself. A captured sequence is judged by the value it captured.
    /// </summary>
    public static bool EnumeratesItsOwnKind(object value) =>
        OwnKindInterface(CapturedSequence.Original(value).GetType()) is not null;

    /// <summary>
    /// The items of <paramref name="value"/> through the <see cref="IEnumerable{T}"/> that enumerates its own kind,
    /// when it has one, and otherwise null. The non-generic <see cref="IEnumerable"/> can enumerate another view
    /// (an explicit implementation, or another <see cref="IEnumerable{T}"/> the type also implements), so the items
    /// are read through the interface that matched. A captured sequence is read through the capture when it is of
    /// that view, so a sequence read only once isn't read again.
    /// </summary>
    public static IEnumerable? ItemsOf(object value)
    {
        var original = CapturedSequence.Original(value);
        if (OwnKindInterface(original.GetType()) is not { } ownKind)
            return null;

        var source = ownKind.IsInstanceOfType(value) ? value : original;
        return Readers.GetOrAdd(ownKind, static type => CreateReader(type))(source);
    }

    private static Type? OwnKindInterface(Type type) =>
        OwnKindInterfaces.GetOrAdd(type, static candidate => FindOwnKind(candidate));

    /// <summary>
    /// Whether two values whose types enumerate their own kind are equal: their own equality finds them equal and so
    /// do their items, compared by Shouldly's own rules, in order or in any order. A pair already being compared is
    /// equal, so a structure that refers to itself doesn't recurse without end.
    /// </summary>
    public static bool Equal(object expected, object actual, IEnumerable expectedItems, IEnumerable actualItems, bool ignoreOrder = false)
    {
        expected = CapturedSequence.Original(expected);
        actual = CapturedSequence.Original(actual);

        var comparing = s_comparing ??= [];
        for (var i = 0; i < comparing.Count; i++)
        {
            if (ReferenceEquals(comparing[i].Expected, expected) && ReferenceEquals(comparing[i].Actual, actual))
                return true;
        }

        comparing.Add((expected, actual));
        try
        {
            if (!EqualityComparer<object?>.OwnEquality(expected, actual))
                return false;

            return ignoreOrder
                ? UnorderedCollection.MatchOneForOne(
                    actualItems.Cast<object?>(),
                    expectedItems.Cast<object?>(),
                    static (actualItem, expectedItem) => Equality<object?>.Default.Equal(actualItem, expectedItem))
                : Equality.MatchInOrder(
                    actualItems.Cast<object?>(),
                    expectedItems.Cast<object?>(),
                    static (actualItem, expectedItem) => Equality<object?>.Default.Equal(actualItem, expectedItem));
        }
        finally
        {
            comparing.RemoveAt(comparing.Count - 1);
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the interfaces of a type that has a live instance. If trimming removed the one that enumerates its own kind, the value is compared by its items as before.")]
    private static Type? FindOwnKind(Type type)
    {
        // An array is a collection, even where array covariance makes its element type assignable to it, as
        // object[][] looks like an IEnumerable<object[]> that enumerates its own kind.
        if (type == typeof(string) || type.IsArray)
            return null;

        foreach (var @interface in type.GetInterfaces())
        {
            if (!@interface.IsGenericType || @interface.GetGenericTypeDefinition() != typeof(IEnumerable<>))
                continue;

            var elementType = @interface.GenericTypeArguments[0];

            // object is assignable from every type, and a collection implements the non-generic framework interfaces
            // itself, so either would make an ordinary collection (List<object>, List<IEnumerable>) look like it
            // enumerated its own kind.
            if (elementType == typeof(object) ||
                elementType is { IsInterface: true, IsGenericType: false } && FrameworkTypes.ShipsWithDotNet(elementType))
                continue;

            if (!(elementType.IsAssignableFrom(type) || type.IsAssignableFrom(elementType)))
                continue;

            // A generic collection whose items are themselves collections or arrays is an ordinary collection, not a
            // value that enumerates its own kind, as List<List<int>> and List<object[]> are (issue #1579).
            if (type.IsGenericType && IsCollection(type) && IsCollectionOrArray(elementType))
                continue;

            return @interface;
        }

        return null;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the interfaces of a type that has a live instance. If trimming removed a collection interface, the collection is compared by its items as a sequence as before.")]
    private static bool IsCollection(Type type)
    {
        if (type.IsArray || typeof(ICollection).IsAssignableFrom(type))
            return true;

        foreach (var @interface in type.GetInterfaces())
        {
            if (@interface.IsGenericType &&
                (@interface.GetGenericTypeDefinition() == typeof(ICollection<>) ||
                 @interface.GetGenericTypeDefinition() == typeof(IReadOnlyCollection<>)))
                return true;
        }

        return false;
    }

    private static bool IsCollectionOrArray(Type type) =>
        type.IsArray || type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type);

    // The interface is one the type implements, so it is already constructed, and no MakeGenericType is needed.
#if NET5_0_OR_GREATER
    [DynamicDependency(nameof(IEnumerable<int>.GetEnumerator), typeof(IEnumerable<>))]
    [DynamicDependency(nameof(IEnumerator<int>.Current), typeof(IEnumerator<>))]
#endif
    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the interfaces of a type that has a live instance. If trimming removed the one that enumerates its own kind, the value is compared by its items as before. IEnumerable<T>.GetEnumerator is rooted by the DynamicDependency attribute above.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "IEnumerable<T>.GetEnumerator and IEnumerator<T>.Current are rooted by the DynamicDependency attributes above.")]
    private static Func<object, IEnumerable> CreateReader(Type @interface)
    {
        var getEnumerator = @interface.GetMethod(nameof(IEnumerable<int>.GetEnumerator))!;
        var current = getEnumerator.ReturnType.GetProperty(nameof(IEnumerator<int>.Current))!;
        return value => Read(() => (IEnumerator)getEnumerator.Invoke(value, null)!, current.GetValue);
    }

    // The items are read by the interface's own Current: the same item type can have more than one IEnumerator<T>.
    // The enumerator is opened here, so that items nothing goes on to read leave none open.
    private static IEnumerable Read(Func<IEnumerator> open, Func<IEnumerator, object?> current)
    {
        var items = open();
        try
        {
            while (items.MoveNext())
                yield return current(items);
        }
        finally
        {
            (items as IDisposable)?.Dispose();
        }
    }
}
