namespace Shouldly.Internals.Failures;

/// <summary>
/// The two ends of a range, as a failure message shows them: each formatted as any other value in a message is.
/// </summary>
sealed class Bounds(object? from, object? to)
{
    public override string ToString() =>
        $"{{ from = {from.ToStringAwesomely()}, to = {to.ToStringAwesomely()} }}";
}
