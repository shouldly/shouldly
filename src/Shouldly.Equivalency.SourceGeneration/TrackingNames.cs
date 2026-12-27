namespace Shouldly.Equivalency.SourceGeneration;

/// <summary>
/// The names of the generator's steps, for tests to check that an edit doesn't run more of them than it should.
/// </summary>
internal static class TrackingNames
{
    /// <summary>What each call asks for.</summary>
    public const string Calls = "Calls";

    /// <summary>What the attributes on each type, and on the assembly, ask for.</summary>
    public const string Attributes = "Attributes";

    /// <summary>The shapes to generate, each once.</summary>
    public const string Shapes = "Shapes";

    /// <summary>The problems to report, each once.</summary>
    public const string Problems = "Problems";
}
