namespace Shouldly.Internals.Failures;

/// <summary>
/// Words a delegate that should have returned a task and returned null. There is nothing to wait for, so an
/// assertion on the task reports that rather than the <see cref="NullReferenceException"/> awaiting it would throw.
/// </summary>
static class NullTaskWording
{
    public const string Outcome = "but the delegate returned a null task";
}
