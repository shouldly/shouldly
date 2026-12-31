using Shouldly.Internals;

namespace Shouldly.Equivalency;

/// <summary>
/// The way from the root of a comparison to a node. A path shares its beginning with the path of the node above it, so
/// the paths of a graph take memory in proportion to its depth, not to the square of it.
/// </summary>
internal sealed class EquivalencyPath
{
    public static readonly EquivalencyPath Root = new(null, SegmentKind.Text, "", 0, 0);

    private readonly EquivalencyPath? _parent;
    private readonly SegmentKind _kind;

    // The segment's text, a dictionary key, the path whose last segment gets another type, or null for an element. A key
    // is written out only for a failure: it can have a ToString that never ends, and be equal to the other side's.
    private readonly object? _value;
    private readonly int _index;

    // The type the node was compared as, once known, and the one it is declared as. Like the index, they are put into
    // words only for a failure, as most nodes are equal.
    private readonly Type? _comparedType;
    private readonly Type? _declaredType;

    private EquivalencyPath(EquivalencyPath? parent, SegmentKind kind, object? value, int index, int length, Type? comparedType = null, Type? declaredType = null)
    {
        _parent = parent;
        _kind = kind;
        _value = value;
        _index = index;
        Length = length;
        _comparedType = comparedType;
        _declaredType = declaredType;
    }

    private enum SegmentKind : byte
    {
        Text,
        Element,
        Key,
        Annotated
    }

    /// <summary>The number of segments.</summary>
    public int Length { get; }

    public EquivalencyPath Append(string segment) =>
        new(this, SegmentKind.Text, segment, 0, Length + 1);

    /// <summary>Adds a segment for an item of a sequence.</summary>
    public EquivalencyPath AppendElement(int index) =>
        new(this, SegmentKind.Element, null, index, Length + 1);

    /// <summary>Adds a segment for the value a dictionary has for a key.</summary>
    public EquivalencyPath AppendKey(object? key) =>
        new(this, SegmentKind.Key, key, 0, Length + 1);

    /// <summary>Adds the type of the node to the last segment.</summary>
    /// <param name="comparedType">The type it was compared as.</param>
    /// <param name="declaredType">The type it is declared as, if known, which may be the one to name.</param>
    public EquivalencyPath AnnotateWith(Type comparedType, Type? declaredType) =>
        _parent is null
            ? new(this, SegmentKind.Text, "", 0, Length + 1, comparedType, declaredType)
            : _comparedType is null
                ? new(_parent, _kind, _value, _index, Length, comparedType, declaredType)
                : new(_parent, SegmentKind.Annotated, this, 0, Length, comparedType, declaredType);

    /// <summary>The segments, the root's first.</summary>
    /// <param name="show">What to write in place of a dictionary key, when not the key itself.</param>
    public IReadOnlyList<string> ToSegments(Func<object?, object?>? show = null)
    {
        var segments = new string[Length];
        for (var path = this; path._parent is not null; path = path._parent)
        {
            segments[path.Length - 1] = path.ToSegment(show);
        }

        return segments;
    }

    private string ToSegment(Func<object?, object?>? show)
    {
        var text = _kind switch
        {
            SegmentKind.Element => $"Element [{_index}]",
            SegmentKind.Key => $"[{(show is null ? _value : show(_value)).ToStringAwesomely()}]",
            SegmentKind.Annotated => ((EquivalencyPath)_value!).ToSegment(show),
            _ => (string)_value!
        };

        return _comparedType is null
            ? text
            : $"{text} [{TypeDisplayName.Full(EquivalencyComparison.TypeToName(_comparedType, _declaredType))}]";
    }
}
