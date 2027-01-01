using Shouldly.Internals;

namespace Shouldly.DifferenceHighlighting;

/// <summary>
/// Highlights the differences between an actual and an expected sequence in a failure message: the actual
/// sequence's items, with each that differs from the expected one marked with asterisks.
/// </summary>
static class DifferenceHighlighter
{
    private const string HighlightCharacter = "*";

    /// <summary>
    /// The highlighted differences, or null when the two aren't sequences a message shows item by item, or when no
    /// item the message shows differs: a list with nothing marked in it would only repeat the actual value.
    /// </summary>
    public static string? Between(Differences differences) =>
        Find(differences) is { FirstIndex: not null } found &&
        Text(found.Positions, found.CutShort, out var markedAny) is var text &&
        markedAny
            ? text
            : null;

    /// <summary>
    /// What walking the two in step found, when they were compared as sequences a message shows item by item.
    /// Values judged whole by an equality rule were not compared item by item and are not highlighted.
    /// </summary>
    public static SequenceDifference? Find(Differences differences) =>
        differences.Step?.Kind != EqualityStepKind.Rule &&
        differences.Actual is not null &&
        differences.Expected is not null &&
        differences.Actual.TryGetEnumerable(out _) &&
        differences.Expected.TryGetEnumerable(out _)
            ? differences.InOrder
            : null;

    /// <summary>
    /// The items of an actual sequence, as many as a message shows, with those at <paramref name="differing"/> marked.
    /// </summary>
    /// <param name="actual">The actual sequence.</param>
    /// <param name="differing">The indexes of the items that differ, in order.</param>
    public static string Mark(IReadOnlyList<object?> actual, IReadOnlyList<int> differing)
    {
        var shown = Math.Min(actual.Count, ShouldlyConfiguration.MaxEnumerableItemsInMessages);
        var positions = new List<WalkedPosition>(shown);
        var next = 0;
        for (var i = 0; i < shown; i++)
        {
            var differs = next < differing.Count && differing[next] == i;
            if (differs)
                next++;

            positions.Add(new(HasActual: true, actual[i], differs));
        }

        return Text(positions, cutShort: shown < actual.Count, out _);
    }

    private static string Text(IEnumerable<WalkedPosition> positions, bool cutShort, out bool markedAny)
    {
        using var _ = StringHelpers.BeginItemBudget();
        var items = new List<string?>();
        var truncated = false;
        markedAny = false;

        foreach (var position in positions)
        {
            if (!StringHelpers.TryConsumeItem())
            {
                truncated = true;
                break;
            }

            if (position.Differs)
                markedAny = true;

            items.Add(Format(position));
        }

        if (truncated || cutShort)
            items.Add(StringHelpers.EnumerableTruncationMarker);

        return "[" + string.Join(", ", items) + "]";
    }

    private static string? Format(WalkedPosition position)
    {
        if (!position.HasActual)
            return HighlightCharacter;

        var formatted = position.Actual.ToStringAwesomely();
        return position.Differs ? HighlightCharacter + formatted + HighlightCharacter : formatted;
    }
}
