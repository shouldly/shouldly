namespace Shouldly;

/// <summary>
/// Shared <see cref="ObsoleteAttribute"/> text for the exception assertions that accept a
/// <see cref="Task"/> instance rather than a <see cref="Func{Task}"/>. See shouldly/shouldly#789.
/// </summary>
internal static class TaskOverloadObsolescence
{
    public const string Throw =
        Advice + "Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). " + Reason;

    public const string NotThrow =
        Advice + "Should.NotThrow(DoWorkAsync) or Should.NotThrow(() => task). " + Reason;

    public const string ThrowAsync =
        Advice + "Should.ThrowAsync<T>(DoWorkAsync) or Should.ThrowAsync<T>(() => task). " + Reason;

    public const string NotThrowAsync =
        Advice + "Should.NotThrowAsync(DoWorkAsync) or Should.NotThrowAsync(() => task). " + Reason;

    private const string Advice = "Pass a Func<Task> instead of a Task instance, e.g. ";

    private const string Reason =
        "A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously " +
        "(argument validation, for example) escapes the assertion instead of being caught by it.";
}
