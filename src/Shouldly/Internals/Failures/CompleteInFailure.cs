namespace Shouldly.Internals.Failures;

/// <summary>
/// A task or delegate should have completed within a timeout.
/// </summary>
sealed class CompleteInFailure([CallerMemberName] string name = "") : Failure(name, negated: false)
{
    /// <summary>
    /// What was running, and how long it was given.
    /// </summary>
    public FailureMessage With(string what, TimeSpan timeout) =>
        new(this, sentence => Word(sentence, what, timeout));

    /// <summary>
    /// The delegate returned null rather than a task.
    /// </summary>
    public FailureMessage WithNullTaskFromDelegate(TimeSpan timeout) =>
        new(this, sentence => Word(sentence, "Task", timeout, NullTaskWording.Outcome));

    /// <summary>
    /// The task was null.
    /// </summary>
    public FailureMessage WithNoTask(TimeSpan timeout) =>
        new(this, sentence => Word(sentence, "Task", timeout, "but was null"));

    internal static string Word(Sentence sentence, object? expectedValue, TimeSpan? timeout, string outcome = "but did not") =>
        $"""

         {expectedValue}
             should complete in
         {timeout}
             {outcome}
         """;
}
