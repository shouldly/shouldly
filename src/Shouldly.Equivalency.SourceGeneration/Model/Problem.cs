using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Shouldly.Equivalency.SourceGeneration.Model;

/// <summary>Why a type can't have a shape, to be reported as a diagnostic.</summary>
internal sealed record Problem(string TypeName, string Reason, LocationInfo Location)
{
    public Diagnostic ToDiagnostic(Compilation compilation) =>
        Diagnostic.Create(Diagnostics.NoShapeCanBeGenerated, Location.In(compilation), TypeName, Reason);
}

/// <summary>Where a <see cref="Location"/> is, without the syntax tree it holds on to.</summary>
internal sealed record LocationInfo(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
{
    public static LocationInfo From(Location location) =>
        new(location.SourceTree?.FilePath ?? "", location.SourceSpan, location.GetLineSpan().Span);

    /// <summary>The location in the current syntax tree, without which <c>#pragma warning disable</c> has no effect on it.</summary>
    public Location In(Compilation compilation) =>
        compilation.SyntaxTrees.FirstOrDefault(tree => tree.FilePath == FilePath && Span.End <= tree.Length) is { } tree
            ? Location.Create(tree, Span)
            : Location.Create(FilePath, Span, LineSpan);
}
