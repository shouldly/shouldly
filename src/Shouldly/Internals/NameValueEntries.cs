using System.Collections.Specialized;

namespace Shouldly.Internals;

/// <summary>
/// The entries of a <see cref="NameValueCollection"/>, such as a query string or a set of headers. It is a dictionary
/// from each key to the values added under it, but it implements none of the dictionary interfaces and enumerates only
/// its keys, so reading it as any other collection is read would leave its values out (issue #1541).
/// </summary>
static class NameValueEntries
{
    /// <summary>
    /// Each key with an array of its values, or with null when only null was added under it. The values are in the order
    /// they were added in. A key may be null: <c>HttpUtility.ParseQueryString("flag")</c> has <c>"flag"</c> under one.
    /// </summary>
    /// <remarks>
    /// Read by position, as looking a key up asks the collection's own comparer. <c>GetValues</c> tells two values from
    /// one with a comma in it, which the indexer doesn't, and an entry with no value from one that isn't there.
    /// </remarks>
    public static List<DictionaryEntry> Of(NameValueCollection collection)
    {
        var entries = new List<DictionaryEntry>(collection.Count);
        for (var i = 0; i < collection.Count; i++)
            entries.Add(new(collection.GetKey(i)!, collection.GetValues(i)));

        return entries;
    }

    /// <summary>
    /// The entries of two values that are both <see cref="NameValueCollection"/>s. False when either isn't one.
    /// </summary>
    public static bool TryReadBoth(
        object actual,
        object expected,
        [NotNullWhen(true)] out List<DictionaryEntry>? actualEntries,
        [NotNullWhen(true)] out List<DictionaryEntry>? expectedEntries)
    {
        if (CapturedSequence.Original(actual) is NameValueCollection actualCollection &&
            CapturedSequence.Original(expected) is NameValueCollection expectedCollection)
        {
            actualEntries = Of(actualCollection);
            expectedEntries = Of(expectedCollection);
            return true;
        }

        actualEntries = null;
        expectedEntries = null;
        return false;
    }
}
