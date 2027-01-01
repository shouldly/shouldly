namespace Shouldly.Internals.Failures;

/// <summary>
/// How a failure to contain, or not contain, an element satisfying a condition is worded.
/// </summary>
static class ContainConditionWording
{
    internal static string Word(Sentence sentence, string? condition, int? matchCount)
    {
        var elementPhrase = matchCount.HasValue
            ? matchCount.Value + " element(s)"
            : "an element";

        return
            $"""
             {SubjectOf(sentence)}
                 {sentence.Phrase} {elementPhrase} satisfying the condition
             {condition}
                 but {(sentence.Negated ? "does" : "does not")}
             """;
    }

    internal static string WordMatched(Sentence sentence, string condition, object? matchingElements) =>
        $"""
         {SubjectOf(sentence)}
             {sentence.Phrase} an element satisfying the condition
         {condition}
             but
         {matchingElements.ToStringAwesomely()}
             do
         """;

    private static string? SubjectOf(Sentence sentence) =>
        sentence.Subject == "null" ? sentence.ActualText : sentence.Subject;
}
