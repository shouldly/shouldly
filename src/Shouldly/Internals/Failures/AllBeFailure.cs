using ExpressionToString;

namespace Shouldly.Internals.Failures;

/// <summary>
/// Every element of a collection should have satisfied a condition.
/// </summary>
sealed class AllBeFailure([CallerMemberName] string name = "") : Failure(name, negated: false)
{
    /// <summary>
    /// The condition, and the elements that did not satisfy it.
    /// </summary>
    /// <param name="condition">The body of the predicate.</param>
    /// <param name="source">The predicate's source text, if the assertion captured it.</param>
    /// <param name="failingElements">The elements that did not satisfy it.</param>
    public FailureMessage With(Expression condition, string? source, object? failingElements) =>
        new(this, sentence => Word(sentence, failingElements, PredicateSource.Body(source) ?? ExpressionStringBuilder.ToString(condition)));

    internal static string Word(Sentence sentence, object? expectedValue, string condition)
    {
        var subject = sentence.Subject;
        if (NullEquivalence.IsNull(sentence.Actual))
        {
            return $"""
                    {subject}
                        should satisfy the condition
                    {condition}
                        but was
                    null
                    """;
        }

        var expected = expectedValue.ToStringAwesomely();
        return $"""
                {subject}
                    should satisfy the condition
                {condition}
                    but
                {expected}
                    do not
                """;
    }
}
