namespace Shouldly.Internals;

/// <summary>
/// The failures of the elements of a sequence that did not satisfy a condition, each under the element's index. Holds no more of them than a failure message shows.
/// </summary>
sealed class ElementFailures
{
    private readonly int _limit = ShouldlyConfiguration.MaxEnumerableItemsInMessages;
    private readonly List<(string Label, string? Message)> _errors = [];
    private bool _truncated;

    /// <summary>Whether any element failed.</summary>
    public bool Any => _errors.Count > 0;

    /// <summary>The first exception that was not an assertion failure, kept as the inner exception for its stack trace.</summary>
    public Exception? Unexpected { get; private set; }

    /// <summary>
    /// Records what the condition threw for the element at <paramref name="index"/>. Returns false, adding nothing to the message, once it holds all the failures it shows, so the caller can stop reading the sequence.
    /// </summary>
    public bool TryAdd(int index, Exception exception)
    {
        // Kept even for the failure the message has no room for, which is the last one the caller reads.
        var isAssertionFailure = exception is ShouldAssertException;
        if (!isAssertionFailure)
            Unexpected ??= exception;

        if (_errors.Count == _limit)
        {
            _truncated = true;
            return false;
        }

        // An assertion failure's message says everything; any other exception is only recognisable by its type.
        _errors.Add(($"Element [{index}]", isAssertionFailure ? exception.Message : $"{exception.GetType().FullName}: {exception.Message}"));
        return true;
    }

    /// <summary>The block of failures for the message, ending with <c>...</c> when more elements failed than it shows.</summary>
    public override string ToString() => AssertionErrorFormatter.FormatErrors(_errors, _truncated);
}