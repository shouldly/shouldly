using Microsoft.CodeAnalysis;
using Shouldly.Equivalency.SourceGeneration.Model;

namespace Shouldly.Equivalency.SourceGeneration.Reading;

/// <summary>
/// Reads the shapes of a type and of every type a comparison of it can reach through its members and items, as far as
/// their declared types tell.
/// </summary>
internal sealed class ShapeCollector(Compilation compilation, Location location, CancellationToken cancellationToken)
{
    // A type can refer to ever deeper types: a Node<T> with a member of type Node<List<T>>.
    private const int MaxNesting = 8;

    private readonly ShapeReader _reader = ShapeReader.For(compilation);
    private readonly HashSet<string> _visited = new(StringComparer.Ordinal);
    private readonly Queue<ITypeSymbol> _toVisit = new();
    private readonly List<ShapeModel> _shapes = [];
    private readonly List<Problem> _problems = [];

    private readonly List<ITypeSymbol> _incidental = [];
    private int _maxNesting = MaxNesting;

    public ShapeRequest ToRequest()
    {
        // Last, so that a type that is also visited for another reason gets its warning.
        var problems = _problems.ToEquatableArray();
        foreach (var type in _incidental)
            Visit(type);

        return new(_shapes.ToEquatableArray(), problems);
    }

    /// <summary>Visits the type of a value in the test, or nothing for a <c>null</c>.</summary>
    public void Visit(ITypeSymbol? type)
    {
        if (type is null)
            return;

        // A type that the code itself names isn't too deep, however deep it is.
        _maxNesting = Math.Max(MaxNesting, NestingOf(type));
        _toVisit.Enqueue(type);
        VisitAll();
    }

    /// <summary>
    /// Visits a type that may or may not be part of what is compared, so it isn't worth a warning if it can't have a
    /// shape.
    /// </summary>
    public void VisitIncidental(ITypeSymbol type) => _incidental.Add(type);

    /// <summary>Visits a type named by an attribute.</summary>
    public void VisitRequested(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { IsUnboundGenericType: true } || !IsClosed(type))
            Report(type, "it has type parameters. Name it with the type arguments it is used with.");
        // The reader has a shape for the few that stand for .NET's internal types, such as IGrouping.
        else if (type is INamedTypeSymbol named && (type.TypeKind == TypeKind.Interface || type.IsAbstract || type.IsStatic) && _reader.Read(named).Shape is null)
            Report(type, "no value is of this type itself. Name the types that derive from it or implement it instead.");
        else
            Visit(type);
    }

    private void VisitAll()
    {
        while (_toVisit.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var type = _toVisit.Dequeue();
            if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
                type = nullable.TypeArguments[0];

            if (type is IArrayTypeSymbol array)
                _toVisit.Enqueue(array.ElementType);
            else if (type is INamedTypeSymbol { TypeKind: not TypeKind.Error, IsRefLikeType: false } named &&
                     named.SpecialType is not (SpecialType.System_Object or SpecialType.System_Void) &&
                     NestingOf(named) <= _maxNesting &&
                     IsClosed(named))
            {
                var read = _reader.Read(named);
                if (!_visited.Add(read.Key))
                    continue;

                if (read.Shape is not null)
                    _shapes.Add(read.Shape);
                if (read.Problem is not null)
                    Report(named, read.Problem);
                foreach (var reached in read.Reaches)
                    _toVisit.Enqueue(reached);
            }
        }
    }

    private void Report(ITypeSymbol type, string reason) =>
        _problems.Add(new(type.ToDisplayString(), reason, LocationInfo.From(location)));

    private static bool IsClosed(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol => false,
        IArrayTypeSymbol array => IsClosed(array.ElementType),
        INamedTypeSymbol { IsAnonymousType: true } => type.GetMembers().OfType<IPropertySymbol>().All(property => IsClosed(property.Type)),
        INamedTypeSymbol named => named.TypeArguments.All(IsClosed) && (named.ContainingType is null || IsClosed(named.ContainingType)),
        _ => true
    };

    private static int NestingOf(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => 1 + NestingOf(array.ElementType),
        INamedTypeSymbol { IsAnonymousType: true } => type.GetMembers().OfType<IPropertySymbol>().Select(property => NestingOf(property.Type)).DefaultIfEmpty().Max(),
        INamedTypeSymbol named => Math.Max(
            named.TypeArguments.IsEmpty ? 0 : 1 + named.TypeArguments.Max(NestingOf),
            // A type nested in a Node<T> has that T too.
            named.ContainingType is null ? 0 : NestingOf(named.ContainingType)),
        _ => 0
    };
}
