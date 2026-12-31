using Shouldly.DifferenceHighlighting;
using Shouldly.Internals;
using Shouldly.Internals.Failures;

namespace Shouldly.Equivalency;

internal enum EquivalencyDifferenceKind
{
    /// <summary>The values at the path are not equal.</summary>
    ValueMismatch,

    /// <summary>
    /// Many items differ between two sequences of plain values, which are shown whole with those items marked.
    /// </summary>
    ItemsMismatch,

    /// <summary>A member present on the expectation does not exist on the actual object.</summary>
    MissingMember,

    /// <summary>A key present in the expected dictionary was not found in the actual dictionary.</summary>
    MissingKey,

    /// <summary>The actual dictionary contains keys the expectation does not.</summary>
    UnexpectedKeys,

    /// <summary>No element in the actual collection is equivalent to an expected element (order-insensitive).</summary>
    MissingElement,

    /// <summary>The comparison selected zero members, which would make the assertion vacuously pass.</summary>
    VacuousComparison,

    /// <summary>A type whose contents are not exposed through public properties, so member-wise comparison cannot judge it.</summary>
    OpaqueType,

    /// <summary>Reading a member on actual and/or expected threw an exception.</summary>
    MemberAccessFailed,

    /// <summary>The comparison was stopped at this path, where the values nest too deeply for the stack.</summary>
    NestedTooDeeply,
}

/// <summary>
/// One difference found while comparing two object graphs, anchored to a path from the root.
/// </summary>
internal sealed class EquivalencyDifference
{
    private readonly EquivalencyPath _path;
    private readonly string? _detail;
    private readonly bool _explainsValues;
    private readonly Func<object?, object?>? _show;
    private readonly IReadOnlyList<int>? _differingItems;

    public EquivalencyDifference(
        EquivalencyDifferenceKind kind,
        EquivalencyPath path,
        object? expected,
        object? actual,
        string? detail = null,
        Exception? expectedException = null,
        Exception? actualException = null,
        bool explainsValues = false,
        Func<object?, object?>? show = null,
        IReadOnlyList<int>? differingItems = null)
    {
        Kind = kind;
        _path = path;
        Expected = expected;
        Actual = actual;
        _detail = detail;
        _explainsValues = explainsValues;
        _show = show;
        _differingItems = differingItems;
        ExpectedException = expectedException;
        ActualException = actualException;
    }

    /// <summary>
    /// The same difference, with what <paramref name="show"/> makes of each value in its place: the two that differ, and
    /// the dictionary keys on the path. Values that are replaced are not explained.
    /// </summary>
    public EquivalencyDifference ShowingValuesAs(Func<object?, object?> show)
    {
        var (expected, actual) = (show(Expected), show(Actual));
        var unchanged = ReferenceEquals(expected, Expected) && ReferenceEquals(actual, Actual);
        return new(Kind, _path, expected, actual, _detail, ExpectedException, ActualException, _explainsValues && unchanged, show, _differingItems);
    }

    public EquivalencyDifferenceKind Kind { get; }

    /// <summary>Path segments from the root, each annotated with the compared type where known.</summary>
    public IReadOnlyList<string> PathSegments => _path.ToSegments(_show);

    public object? Expected { get; }

    public object? Actual { get; }

    /// <summary>Kind-specific detail, e.g. the type name a member was missing on.</summary>
    public string? Detail => _explainsValues ? ExplanationWording.ExplainLeafOrNull(Actual, Expected) : _detail;

    /// <summary>The actual items with those that differ marked, for <see cref="EquivalencyDifferenceKind.ItemsMismatch"/>.</summary>
    public string? MarkedItems =>
        _differingItems is not null && Actual is List<object?> items
            ? DifferenceHighlighter.Mark(items, _differingItems)
            : null;

    /// <summary>
    /// Whether this is only that one plain value isn't another: a number, a date or the like, whose text is short. The
    /// two say everything there is to say, unless they read the same, as <see cref="Detail"/> then explains: .NET
    /// Framework writes a double to 15 digits.
    /// </summary>
    public bool IsBetweenPlainValues =>
        Kind == EquivalencyDifferenceKind.ValueMismatch &&
        _detail is null &&
        (Expected is null || Actual is null || Expected.GetType() == Actual.GetType()) &&
        IsPlainOrNull(Expected) &&
        IsPlainOrNull(Actual);

    /// <summary>Whether a value is null or a plain one, as <see cref="IsBetweenPlainValues"/> means it.</summary>
    public static bool IsPlainOrNull(object? value) =>
        value is null or bool or char or Enum or Guid or DateTime or DateTimeOffset or TimeSpan
#if NET8_0_OR_GREATER
            or DateOnly or TimeOnly
#endif
        || Numbers.IsNumber(value);

    /// <summary>The exception thrown when reading the member on the expected object, if any.</summary>
    public Exception? ExpectedException { get; }

    /// <summary>The exception thrown when reading the member on the actual object, if any.</summary>
    public Exception? ActualException { get; }
}
