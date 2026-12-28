namespace Shouldly.Equivalency;

internal enum EquivalencyDifferenceKind
{
    /// <summary>The values at the path are not equal.</summary>
    ValueMismatch,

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

    public EquivalencyDifference(
        EquivalencyDifferenceKind kind,
        EquivalencyPath path,
        object? expected,
        object? actual,
        string? detail = null,
        Exception? expectedException = null,
        Exception? actualException = null)
    {
        Kind = kind;
        _path = path;
        Expected = expected;
        Actual = actual;
        Detail = detail;
        ExpectedException = expectedException;
        ActualException = actualException;
    }

    public EquivalencyDifferenceKind Kind { get; }

    /// <summary>Path segments from the root, each annotated with the compared type where known.</summary>
    public IReadOnlyList<string> PathSegments => _path.ToSegments();

    public object? Expected { get; }

    public object? Actual { get; }

    /// <summary>Kind-specific detail, e.g. the type name a member was missing on.</summary>
    public string? Detail { get; }

    /// <summary>The exception thrown when reading the member on the expected object, if any.</summary>
    public Exception? ExpectedException { get; }

    /// <summary>The exception thrown when reading the member on the actual object, if any.</summary>
    public Exception? ActualException { get; }
}
