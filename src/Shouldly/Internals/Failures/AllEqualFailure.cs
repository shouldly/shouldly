namespace Shouldly.Internals.Failures;

/// <summary>
/// Every element of a collection should have been equal.
/// </summary>
sealed class AllEqualFailure([CallerMemberName] string name = "") : FailureWithoutFacts(name, negated: false)
{
    /// <summary>
    /// The distinct values the collection held, in the order first found, each with how many times it occurred.
    /// </summary>
    public FailureMessage With<T>(IReadOnlyList<(T Value, int Count)> occurrences) =>
        new(this, sentence => Word(sentence, occurrences));

    // A collection that is null or empty has no element that the others could equal.
    protected override string Word(Sentence sentence)
    {
        var subject = sentence.Subject;
        var should = sentence.Phrase;

        if (sentence.Actual is null)
        {
            if (subject != "null")
            {
                return
                    $"""
                     {subject}
                         {should} but was
                     null
                     """;
            }

            return
                $"""
                 null
                     {should}
                 """;
        }

        return
            $"""
             {subject}
                 {should} but was empty
             """;
    }

    private static string Word<T>(Sentence sentence, IReadOnlyList<(T Value, int Count)> occurrences)
    {
        var limit = ShouldlyConfiguration.MaxEnumerableItemsInMessages;
        var lines = occurrences
            .Take(limit)
            .Select(occurrence => $"{occurrence.Value.ToStringAwesomely()} ({Times(occurrence.Count)})")
            .ToList();
        if (occurrences.Count > limit)
            lines.Add(StringHelpers.EnumerableTruncationMarker);

        return
            $"""
             {sentence.Subject}
                 {sentence.Phrase} but had
             {string.Join("\r\n", lines)}
             """;
    }

    private static string Times(int count) =>
        count == 1 ? "1 occurrence" : $"{count} occurrences";
}
