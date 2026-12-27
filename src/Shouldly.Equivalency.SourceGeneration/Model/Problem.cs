using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Shouldly.Equivalency.SourceGeneration.Model;

/// <summary>Why a type can't have a shape, to be reported as a diagnostic.</summary>
internal sealed record Problem(string TypeName, string Reason, LocationInfo Location)
{
    public Diagnostic ToDiagnostic() =>
        Diagnostic.Create(Diagnostics.NoShapeCanBeGenerated, Location.ToLocation(), TypeName, Reason);
}

/// <summary>Where a <see cref="Location"/> is, without the syntax tree it holds on to.</summary>
internal sealed record LocationInfo(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
{
    public static LocationInfo From(Location location) =>
        new(location.SourceTree?.FilePath ?? "", location.SourceSpan, location.GetLineSpan().Span);

    public Location ToLocation() => Location.Create(FilePath, Span, LineSpan);
}
