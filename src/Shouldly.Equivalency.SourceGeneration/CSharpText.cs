using Microsoft.CodeAnalysis.CSharp;

namespace Shouldly.Equivalency.SourceGeneration;

/// <summary>How names and strings are written in C#.</summary>
internal static class CSharpText
{
    public static string Identifier(string name) =>
        SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None
            ? "@" + name
            : name;

    public static string Literal(string value) => SymbolDisplay.FormatLiteral(value, quote: true);
}
