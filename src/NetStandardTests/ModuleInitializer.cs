using System.Runtime.CompilerServices;

namespace NetStandardTests;

internal static class ModuleInitializer
{
    // The rule that UnionScenarios expects of Shouldly.Tests' own module initializer.
    [ModuleInitializer]
    internal static void Initialize() =>
        ShouldlyConfiguration.UseEquality<Label>((expected, actual) =>
            string.Equals(expected.Value?.ToString(), actual.Value?.ToString(), StringComparison.OrdinalIgnoreCase));
}
