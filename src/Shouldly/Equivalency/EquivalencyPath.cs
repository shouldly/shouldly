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

    private EquivalencyPath(EquivalencyPath? parent, string segment, int length)
    {
        _parent = parent;
        _segment = segment;
        Length = length;
    }

    /// <summary>The number of segments.</summary>
    public int Length { get; }

    public EquivalencyPath Append(string segment) =>
        new(this, segment, Length + 1);

    /// <summary>Adds the type of the node to the last segment.</summary>
    public EquivalencyPath AnnotateWith(Type type)
    {
        var annotation = $" [{TypeDisplayName.Full(type)}]";
        return _parent is null
            ? Append(annotation)
            : new(_parent, _segment + annotation, Length);
    }

    /// <summary>The segments, the root's first.</summary>
    public IReadOnlyList<string> ToSegments()
    {
        var segments = new string[Length];
        for (var path = this; path._parent is not null; path = path._parent)
            segments[path.Length - 1] = path._segment;

        return segments;
    }
}
