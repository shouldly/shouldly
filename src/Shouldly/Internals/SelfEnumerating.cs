using System.Collections.Concurrent;

namespace Shouldly.Internals;

/// <summary>
/// Types that enumerate more of their own kind, such as a tree node that enumerates its children, or Newtonsoft.Json's
/// <c>JToken</c>: a type that is a <c>T</c> and an <c>IEnumerable&lt;T&gt;</c>, for a <c>T</c> that is itself an
/// <c>IEnumerable&lt;T&gt;</c>.
/// </summary>
/// <remarks>
/// <para>
/// Walking two of them never reaches a value to compare. Each item is another of the same, down to the ones that
/// enumerate nothing, so all that is compared is the shape of the tree, and any two leaves are equal whatever they
/// hold (issue #1533). So two of them are compared by the type's own equality instead. For a type that defines none,
/// that is reference equality, which can call two values that hold the same different, but never two that differ equal.
/// A failure message then says to register an equality rule, but <c>ShouldNotBe</c> passes and says nothing, as it does
/// for any class that defines no equality.
/// </para>
/// <para>
/// This holds only while nothing but the items would be compared:
/// </para>
/// <list type="bullet">
/// <item>A collection whose items can be something else isn't one of these. A <c>JsonArray</c> enumerates
/// <c>JsonNode</c>s and a composite <c>List&lt;IShape&gt;</c> that is an <c>IShape</c> enumerates shapes, neither
/// of which has to be enumerable.</item>
/// <item>One of these against an ordinary collection is walked, as the other side says what the items should be. One
/// with no items equals an empty list, whatever else it holds, just as it passes <c>ShouldBeEmpty</c>.</item>
/// <item>So are two of them when the caller asked for their items to be compared, with <c>ignoreOrder</c> or a comparer
/// for the items.</item>
/// <item><c>ShouldBeEquivalentTo</c> walks two that are dictionaries, whose keys it compares, and two that derive from
/// one of .NET's collection classes, whose added members it compares (see <see cref="HasMoreThanItems"/>).</item>
/// </list>
/// <para>
/// The rule is only for types whose items never lead to a value. A collection that holds more than its items, or that
/// defines an <c>Equals</c>, is still compared by its items, and an equality rule is how to say otherwise. Nor does it
/// look for a type that reaches itself through another: for a <c>Node</c> that enumerates <c>List&lt;Node&gt;</c>s,
/// that would take in <c>List&lt;Node&gt;</c> itself, and compare plain lists by reference.
/// </para>
/// </remarks>
static class SelfEnumerating
{
    private static readonly ConcurrentDictionary<Type, Type?> ItemTypes = new();

    /// <summary>Whether both values are of types that enumerate more of their own kind.</summary>
    public static bool Are(object expected, object actual) =>
        ItemTypeOf(expected) is not null && ItemTypeOf(actual) is not null;

    /// <summary>
    /// The kind that <paramref name="value"/> both is and enumerates (<c>JToken</c>, for a <c>JObject</c>), or null when
    /// it doesn't enumerate its own kind. A captured sequence is judged by the sequence it captured.
    /// </summary>
    public static Type? ItemTypeOf(object value) =>
        value is IEnumerable and not string
            ? ItemTypes.GetOrAdd(CapturedSequence.Original(value).GetType(), static type => FindItemType(type))
            : null;

    /// <summary>
    /// Whether <c>ShouldBeEquivalentTo</c> has more than the items of <paramref name="value"/> to compare: the keys of
    /// a dictionary, or the members a type adds to the .NET collection class it derives from.
    /// </summary>
    public static bool HasMoreThanItems(object value) =>
        UnorderedCollection.KindOf(value) == UnorderedCollection.Kind.Dictionary ||
        Equivalency.FrameworkTypes.DerivesFromFrameworkCollection(value.GetType());

    /// <summary>
    /// The text a value that enumerates its own kind has for itself, which says what its items can't. Null when it is
    /// any other value, when it doesn't override <see cref="object.ToString"/>, or when it has more items than a
    /// failure message shows, and so is shown by the first of them.
    /// </summary>
    public static string? TextOf(object value)
    {
        if (ItemTypeOf(value) is null ||
            ((IEnumerable)value).Cast<object?>().Skip(ShouldlyConfiguration.MaxEnumerableItemsInMessages).Any())
            return null;

        var original = CapturedSequence.Original(value);
        var text = original.ToString();
        return text == original.GetType().ToString() ? null : text;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the interfaces of a type that has a live instance. Shouldly enumerates it, and trimming keeps the IEnumerable<T> interfaces of a type that is.")]
    private static Type? FindItemType(Type type)
    {
        foreach (var candidate in type.GetInterfaces())
        {
            if (candidate.IsGenericType &&
                candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>) &&
                candidate.GetGenericArguments()[0] is var item &&
                item.IsAssignableFrom(type) &&
                candidate.IsAssignableFrom(item))
                return item;
        }

        return null;
    }
}
