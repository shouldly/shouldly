using Shouldly.DifferenceHighlighting;

namespace Shouldly.Internals.Failures;

/// <summary>
/// How a value failing to be, or not to be, within a tolerance of another is worded.
/// </summary>
static class WithinWording
{
    /// <param name="sentence">The sentence the message is written for.</param>
    /// <param name="expectedValue">The value the actual value should have been within the tolerance of.</param>
    /// <param name="toleranceValue">The tolerance.</param>
    /// <param name="equality">
    /// How the assertion compared the two, or null when that isn't known: a custom assertion that states a tolerance
    /// of a type no built-in assertion on sequences takes.
    /// </param>
    internal static string Word(Sentence sentence, object? expectedValue, object? toleranceValue, Equality? equality)
    {
        var tolerance = toleranceValue.ToStringAwesomely();
        var expected = expectedValue.ToStringAsCompared(sentence.Actual, equality);
        var actualValue = sentence.Actual.ToStringAsCompared(expectedValue, equality);
        var subject = sentence.SubjectOr(actualValue);
        var distance = DistanceBetween(sentence.Actual, expectedValue)?.ToStringAwesomely();
        string closing;
        if (subject != actualValue)
        {
            closing = $"""
                           but was
                       {actualValue}
                       """;
            if (distance is not null)
            {
                closing += $"""

                                 which differs by
                             {distance}
                             """;
            }
        }
        else if (distance is not null)
        {
            // The subject already reads as the actual value, so how far it was from expected stands in for repeating
            // it, and reads as well whether or not the assertion was negated.
            closing = $"""
                           but differs by
                       {distance}
                       """;
        }
        else
        {
            closing = sentence.Negated ? "    but was" : "    but was not";
        }

        var negated = sentence.Negated ? "not " : string.Empty;
        var ignoringOrder = equality is { IgnoresOrder: true } && !UnorderedCollection.IgnoresOrder(sentence.Actual, expectedValue)
            ? " (ignoring order)"
            : string.Empty;

        var message =
            $"""
             {subject}
                 should {negated}be within
             {tolerance}
                 of{ignoringOrder}
             {expected}
             {closing}
             """;

        if (sentence.Negated)
            return message;

        var differences = (equality ?? Equality<object?>.Default).DifferencesBetween(sentence.Actual, expectedValue);
        if (equality is { IgnoresOrder: true })
        {
            message += UnorderedWording.Difference(differences) ?? UnpairedDifference(differences);
        }
        else if (DifferenceHighlighter.Between(differences) is { } difference)
        {
            message += $"""
                        
                            difference
                        {difference}
                        """;
        }
        else if (equality is not null)
        {
            // Two sets of numbers aren't compared in order, so they are told apart by what one has that the other doesn't.
            message += UnorderedWording.Difference(differences);
        }

        return message;
    }

    private static string? UnpairedDifference(Differences found)
    {
        if (found.Unpaired is not { } unpaired)
            return null;

        var lines = new List<string>();
        if (!unpaired.ActualCutShort)
        {
            foreach (var item in unpaired.OnlyInExpected)
                lines.Add($"{item.ToStringAwesomely()} is missing");
        }

        if (!unpaired.ExpectedCutShort)
        {
            foreach (var item in unpaired.OnlyInActual)
                lines.Add($"{item.ToStringAwesomely()} is not expected");
        }

        if (lines.Count == 0)
            return null;

        var limit = ShouldlyConfiguration.MaxEnumerableItemsInMessages;
        var truncated = lines.Count > limit || unpaired.ActualCutShort || unpaired.ExpectedCutShort;
        if (lines.Count > limit)
            lines = lines.Take(limit).ToList();
        if (truncated)
            lines.Add(StringHelpers.EnumerableTruncationMarker);

        return $"""

                    difference
                {string.Join(StringHelpers.LineBreak, lines)}
                """;
    }

    /// <summary>
    /// How far apart two dates, times or durations are, as the assertion measured it against a <see cref="TimeSpan"/>
    /// tolerance: the length of their difference, whichever is later. It reads in the tolerance's own terms, which
    /// two values such as <c>2000-06-01T00:00:00</c> and <c>2000-06-01T01:00:01</c> don't make easy to work out.
    /// Null for any other pair, and for two durations too far apart for a <see cref="TimeSpan"/> to hold.
    /// </summary>
    /// <remarks>
    /// Two numbers aren't given one. Their difference can mostly be read off the values, and two doubles or floats
    /// differ by more digits than either has (3.24d and 3.14159d by 0.09841000000000033d), formatted differently on
    /// .NET Framework than on .NET.
    /// </remarks>
    static TimeSpan? DistanceBetween(object? actual, object? expected)
    {
        try
        {
            return (actual, expected) switch
            {
                (DateTime actualTime, DateTime expectedTime) => (actualTime - expectedTime).Duration(),
                (DateTimeOffset actualTime, DateTimeOffset expectedTime) => (actualTime - expectedTime).Duration(),
                (TimeSpan actualSpan, TimeSpan expectedSpan) => (actualSpan - expectedSpan).Duration(),
                _ => null
            };
        }
        catch (OverflowException)
        {
            // Only two durations can be this far apart: their difference, or its length, is longer than
            // TimeSpan.MaxValue.
            return null;
        }
    }

    /// <summary>
    /// How a custom assertion that states a tolerance, but not how it compared with it, is taken to have compared: as
    /// the built-in assertions on sequences of numbers do with a tolerance of that type. Null for a tolerance of any
    /// other type.
    /// </summary>
    public static Equality? ImpliedBy(object? tolerance) =>
        tolerance switch
        {
            decimal decimalTolerance when decimalTolerance >= 0m => Equality.OfSequences(Equality.WithinTolerance<object?>(decimalTolerance)),
            double doubleTolerance when doubleTolerance >= 0d => Equality.OfSequences(Equality.WithinTolerance<object?>(doubleTolerance)),
            _ => null
        };
}
