namespace Shouldly.Internals.Failures;

/// <summary>
/// A value should have been of, or assignable to, a type, or should not have been.
/// </summary>
sealed class TypeFailure(bool negated = false, [CallerMemberName] string name = "") : Failure(name, negated)
{
    protected override SlotReading? FromSlots(Slots s) =>
        new(new(this, sentence => Word(sentence, s.Expected)), s.Actual);

    public FailureMessage With(Type expected) =>
        new(this, sentence => Word(sentence, expected));

    internal static string Word(Sentence sentence, object? expected)
    {
        var actualType = TypeOf(sentence, expected)?.FullName;

        var actualString = sentence.SubjectShows(actualType) || sentence.Subject == "null" ? " not" : $"""

             {actualType ?? "null"}
             """;

        return
            $"""
             {sentence.Subject}
                 {sentence.Phrase}
             {expected.ToStringAwesomely()}
                 but was{actualString}
             """;
    }

    // Names the type of what a union holds, unless a negated check failed on the union's own type.
    private static Type? TypeOf(Sentence sentence, object? expected)
    {
        if (sentence.Actual is null)
            return null;

        var actual = CapturedSequence.Original(sentence.Actual);
        var ownType = actual.GetType();
        if (!Unions.TryGetContents(actual, out var contents))
            return ownType;

        var heldType = contents?.GetType();
        return sentence.Negated && expected is Type type && heldType != type && type.IsInstanceOfType(actual)
            ? ownType
            : heldType;
    }
}
