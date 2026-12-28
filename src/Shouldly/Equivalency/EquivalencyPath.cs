using Shouldly.Internals;

namespace Shouldly.Equivalency;

/// <summary>
/// The way from the root of a comparison to a node. A path shares its beginning with the path of the node above it, so
/// the paths of a graph take memory in proportion to its depth, not to the square of it.
/// </summary>
internal sealed class EquivalencyPath
{
    public static readonly EquivalencyPath Root = new(null, "", 0);

    private readonly EquivalencyPath? _parent;
    private readonly string _segment;

    // A dictionary key, which comes before the segment's text. It is written out only for a failure: a key can have a
    // ToString that never ends, and be equal to the other side's.
    private readonly bool _hasKey;
    private readonly object? _key;

    private EquivalencyPath(EquivalencyPath? parent, string segment, int length, bool hasKey = false, object? key = null)
    {
        _parent = parent;
        _segment = segment;
        Length = length;
        _hasKey = hasKey;
        _key = key;
    }

    /// <summary>The number of segments.</summary>
    public int Length { get; }

    public EquivalencyPath Append(string segment) =>
        new(this, segment, Length + 1);

    /// <summary>Adds a segment for the value a dictionary has for a key.</summary>
    public EquivalencyPath AppendKey(object? key) =>
        new(this, "", Length + 1, hasKey: true, key);

    /// <summary>Adds the type of the node to the last segment.</summary>
    public EquivalencyPath AnnotateWith(Type type)
    {
        var annotation = $" [{TypeDisplayName.Full(type)}]";
        return _parent is null
            ? Append(annotation)
            : new(_parent, _segment + annotation, Length, _hasKey, _key);
    }

    /// <summary>The segments, the root's first.</summary>
    /// <param name="show">What to write in place of a dictionary key, when not the key itself.</param>
    public IReadOnlyList<string> ToSegments(Func<object?, object?>? show = null)
    {
        var segments = new string[Length];
        for (var path = this; path._parent is not null; path = path._parent)
        {
            segments[path.Length - 1] = path._hasKey
                ? $"[{(show is null ? path._key : show(path._key)).ToStringAwesomely()}]{path._segment}"
                : path._segment;
        }

        return segments;
    }
}
