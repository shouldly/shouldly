using Shouldly.Internals;

namespace Shouldly.Equivalency;

/// <summary>
/// The way from the root of a comparison to a node. A path shares its beginning with the path of the node above it, so
/// the paths of a graph take memory in proportion to its depth, not to the square of it. Its text is only written for
/// a failure.
/// </summary>
internal sealed class EquivalencyPath
{
    public static readonly EquivalencyPath Root = new(default, null);

    private readonly EquivalencyStep _step;
    private readonly Type? _type;

    /// <param name="step">The step that leads to the node.</param>
    /// <param name="type">The type to name the node by, if any.</param>
    public EquivalencyPath(in EquivalencyStep step, Type? type)
    {
        _step = step;
        _type = type;
    }

    public EquivalencyStep StepToMember(string name) =>
        new(this, EquivalencyStepKind.Member, name);

    public EquivalencyStep StepToElement(int index) =>
        new(this, EquivalencyStepKind.Element, null, index);

    /// <summary>The step to an element of a multidimensional array, by its position in the order it is enumerated in.</summary>
    public EquivalencyStep StepToElement(Array array, int position) =>
        new(this, EquivalencyStepKind.ArrayElement, array, position);

    /// <summary>The step to the value a dictionary has for a key.</summary>
    public EquivalencyStep StepToKey(object? key) =>
        new(this, EquivalencyStepKind.Key, key);

    /// <summary>The step that stays at this node.</summary>
    public EquivalencyStep StepToItself() =>
        new(this, EquivalencyStepKind.None);

    /// <summary>The segments, the root's first.</summary>
    /// <param name="show">What to write in place of a dictionary key, when not the key itself.</param>
    public IReadOnlyList<string> ToSegments(Func<object?, object?>? show = null)
    {
        var segments = new List<string>();
        var annotations = "";
        for (var path = this; path._step.From is { } from; path = from)
        {
            if (path._type is not null)
                annotations = $" [{TypeDisplayName.Full(path._type)}]{annotations}";

            // A step that stays at a node only adds to that node's segment. The root has none to add to.
            if (path._step.Kind == EquivalencyStepKind.None && from != Root)
                continue;

            segments.Add(path._step.ToText(show) + annotations);
            annotations = "";
        }

        segments.Reverse();
        return segments;
    }
}

internal enum EquivalencyStepKind
{
    None,
    Member,
    Element,
    ArrayElement,
    Key,
}

/// <summary>
/// The step from a node's path to a node below it. It takes no memory of its own, so a path is only made for a node
/// that has others below it, or that differs.
/// </summary>
internal readonly struct EquivalencyStep(EquivalencyPath from, EquivalencyStepKind kind, object? value = null, int index = 0)
{
    // The name of the member, the array or the key. A key can have a ToString that never ends, and be equal to the
    // other side's, so it is only written for a failure.
    private readonly object? _value = value;
    private readonly int _index = index;

    /// <summary>The path the step starts from. Only the root's own step has none.</summary>
    public EquivalencyPath? From { get; } = from;

    public EquivalencyStepKind Kind { get; } = kind;

    public string ToText(Func<object?, object?>? show) => Kind switch
    {
        EquivalencyStepKind.Member => (string)_value!,
        EquivalencyStepKind.Element => $"Element [{_index}]",
        EquivalencyStepKind.ArrayElement => $"Element [{string.Join(",", IndicesOf((Array)_value!, _index))}]",
        EquivalencyStepKind.Key => $"[{(show is null ? _value : show(_value)).ToStringAwesomely()}]",
        _ => "",
    };

    private static int[] IndicesOf(Array array, int position)
    {
        var indices = new int[array.Rank];
        for (var dimension = array.Rank - 1; dimension >= 0; dimension--)
        {
            indices[dimension] = position % array.GetLength(dimension);
            position /= array.GetLength(dimension);
        }

        return indices;
    }
}
