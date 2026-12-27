using Microsoft.CodeAnalysis;

namespace Shouldly.Equivalency.SourceGeneration;

internal static class Diagnostics
{
    public static readonly DiagnosticDescriptor NoShapeCanBeGenerated = new(
        "SHLDLY2001",
        "No equivalency shape can be generated for a type",
        "No equivalency shape can be generated for '{0}': {1}",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://docs.shouldly.org/documentation/analyzers/shldly2001");
}
