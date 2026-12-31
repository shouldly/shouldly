using System.Runtime.CompilerServices;

namespace NetStandardTests;

internal static class ModuleInitializer
{
    // UnionScenarios needs this rule.
    [ModuleInitializer]
    internal static void Initialize() =>
        ShouldlyConfiguration.UseEquality<Label>((expected, actual) =>
            string.Equals(expected.Value?.ToString(), actual.Value?.ToString(), StringComparison.OrdinalIgnoreCase));
}
