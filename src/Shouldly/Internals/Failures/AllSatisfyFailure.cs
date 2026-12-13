namespace Shouldly.Internals.Failures;

/// <summary>
/// Every element of a collection should have passed the assertions of a condition.
/// </summary>
sealed class AllSatisfyFailure([CallerMemberName] string name = "") : Failure(name, negated: false)
{
    /// <summary>
    /// The failures of the elements that did not satisfy the condition, each headed by the element's index.
    /// </summary>
    public FailureMessage With(string errors) =>
        new(this, sentence => Word(sentence, errors));

    internal static string Word(Sentence sentence, string errors) =>
        NullEquivalence.IsNull(sentence.Actual)
            ? $"""
               {sentence.Subject}
                   should all satisfy the condition specified but was
               null
               """
            : $"""
               {sentence.Subject}
                   should all satisfy the condition specified, but some elements do not.
               The following errors were found ...
               {errors}
               """;
}
