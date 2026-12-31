namespace Shouldly.Tests.TestHelpers;

/// <summary>
/// The test project and framework that are running. Several run at once from the same source folder, so a file a test
/// writes there needs a name of its own in each.
/// </summary>
public static class TestRun
{
    /// <summary>Such as <c>Shouldly.Tests-net8</c>, or <c>-net4</c> on .NET Framework.</summary>
    public static readonly string Name =
        $"{typeof(TestRun).Assembly.GetName().Name}-net{Environment.Version.Major}";
}
