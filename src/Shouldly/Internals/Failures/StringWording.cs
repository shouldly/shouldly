using Shouldly.DifferenceHighlighting;

namespace Shouldly.Internals.Failures;

/// <summary>
/// How a string failing to equal another under string comparison options is worded.
/// </summary>
static class StringWording
{
    internal static string Word(Sentence sentence, ComparedStrings strings)
    {
        var actualValue = Echo(strings.Actual);
        var expectedValue = Echo(strings.Expected);
        if (actualValue == expectedValue && actualValue?.Contains(@"\r") == true &&
            ShouldlyConfiguration.EscapeStyle == EscapeStyle.CStyle && strings.Actual != strings.Expected)
        {
            actualValue = Echo(strings.Actual, distinguishCarriageReturns: true);
            expectedValue = Echo(strings.Expected, distinguishCarriageReturns: true);
        }

        // With no source text to show, the rendered value stands in for it. Using the same echo means the
        // "but was" line below collapses to " not" instead of repeating it.
        var subject = sentence.SubjectOr(actualValue);
        var withOption = string.IsNullOrEmpty(strings.Options) ? null : $" with options: {strings.Options}";

        string actual;
        if (sentence.Negated)
        {
            // The values were equal under the options, so repeating actual adds nothing when it reads the same (#304),
            // while differing text (e.g. under IgnoreCase) is shown so the reader sees what matched.
            actual = actualValue == expectedValue
                ? string.Empty
                : $"""

                   {actualValue}
                   """;
        }
        else if (subject == actualValue)
        {
            actual = " not";
        }
        else
        {
            actual = $"""

                      {actualValue}
                      """;
        }

        var message =
            $"""
             {subject}
                 {sentence.Phrase}{withOption}
             {expectedValue}
                 but was{actual}
             """;

        // A negated assertion fails only when the values matched, so there's no difference to highlight.
        if (sentence.Negated)
            return message;

        // Differences come from the full values. Truncating first would let a difference that
        // sits past the echo budget disappear from the message entirely.
        var differences = new StringDifferenceHighlighter(strings.Sensitivity).HighlightDifferences(strings.Expected, strings.Actual);

        if (strings.DifferOnlyInCase)
        {
            message +=
                """

                    which differs only in case
                """;
        }

        if (differences != null)
        {
            message +=
                $"""
                 
                     difference
                 {differences}
                 """;
        }

        return message;
    }

    // Renders a value for the "should be X but was Y" lines, clipped to
    // ShouldlyConfiguration.MaxStringLengthInMessages. Truncation is always announced —
    // silently swallowing the tail leaves no clue that the printed value is partial.
    private static string? Echo(string? value, bool distinguishCarriageReturns = false)
    {
        var limit = ShouldlyConfiguration.MaxStringLengthInMessages;

        var shown = value != null && value.Length > limit ? value[..limit] : value;
        var echo = (distinguishCarriageReturns ? shown?.WithVisibleCarriageReturns() : shown).ToStringAwesomely();
        if (value == null || value.Length <= limit)
            return echo;

        return $"{echo} " +
               $"(truncated to {limit} of {value.Length} characters, see " +
               $"{nameof(ShouldlyConfiguration)}.{nameof(ShouldlyConfiguration.MaxStringLengthInMessages)})";
    }
}
