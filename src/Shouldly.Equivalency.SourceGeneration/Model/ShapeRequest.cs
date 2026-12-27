namespace Shouldly.Equivalency.SourceGeneration.Model;

/// <summary>What one call or attribute asks for.</summary>
internal sealed record ShapeRequest(EquatableArray<ShapeModel> Shapes, EquatableArray<Problem> Problems)
{
    /// <summary>The shapes a number of requests ask for: each type once, in an order that doesn't depend on theirs.</summary>
    public static EquatableArray<ShapeModel> ShapesOf(IEnumerable<ShapeRequest> requests) =>
        requests
            .SelectMany(request => request.Shapes)
            .GroupBy(shape => shape.Key, StringComparer.Ordinal)
            .Select(sameType => sameType.First())
            .OrderBy(shape => shape.Key, StringComparer.Ordinal)
            .ToEquatableArray();

    /// <summary>The problems of a number of requests, each once.</summary>
    public static EquatableArray<Problem> ProblemsOf(IEnumerable<ShapeRequest> requests) =>
        requests.SelectMany(request => request.Problems).Distinct().ToEquatableArray();
}
