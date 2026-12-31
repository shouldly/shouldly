using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Shouldly.SourceGeneration.Model;

namespace Shouldly.SourceGeneration.Reading;

/// <summary>What there is to generate for one type.</summary>
/// <param name="Shape">Null for a type that needs no shape, or can't have one.</param>
/// <param name="Problem">Why it can't have one.</param>
/// <param name="Reaches">The types a comparison goes on to from this one: those of its members and items.</param>
internal sealed record ReadType(string Key, ShapeModel? Shape, string? Problem, IReadOnlyList<ITypeSymbol> Reaches);

/// <summary>
/// Reads the shape of one type at a time, and once for each type in a compilation. The generator runs on every
/// keystroke, over every call, and a project's calls mostly compare the same few types.
/// </summary>
internal sealed class ShapeReader
{
    // Lives as long as the compilation whose symbols it holds.
    private static readonly ConditionalWeakTable<Compilation, ShapeReader> Readers = new();

    private readonly Compilation _compilation;
    private readonly TypeNames _names;
    private readonly ConcurrentDictionary<ITypeSymbol, ReadType> _read = new(SymbolEqualityComparer.Default);

    private ShapeReader(Compilation compilation)
    {
        _compilation = compilation;
        _names = new(compilation);
    }

    public static ShapeReader For(Compilation compilation) =>
        Readers.GetValue(compilation, static c => new(c));

    public ReadType Read(INamedTypeSymbol type) =>
        _read.GetOrAdd(type, t =>
        {
            var reaches = new List<ITypeSymbol>();
            var shape = ShapeOf((INamedTypeSymbol)t, reaches, out var problem);
            return new(TypeNames.InMetadata(t), shape, problem, reaches);
        });

    private ShapeModel? ShapeOf(INamedTypeSymbol type, List<ITypeSymbol> reaches, out string? problem)
    {
        problem = null;
        if (TypeTraits.IsBuiltInLeaf(type))
            return null;

        // A union is compared by what it holds, whatever else it is.
        if (TypeTraits.FindValueOfUnion(type) is { } value)
        {
            reaches.AddRange(TypeTraits.CaseTypesOf(type));
            return type.IsAbstract ? null : UnionOf(type, value, out problem);
        }

        var definesEquality = TypeTraits.DefinesEquality(type, _compilation);
        var kind = TypeTraits.KindOf(type, definesEquality);

        // No value is of an interface or an abstract type itself. What a collection interface holds needs a shape.
        if ((type.TypeKind == TypeKind.Interface || type.IsAbstract) && !IsHeldAs(type, kind))
        {
            reaches.AddRange(type.TypeArguments);
            reaches.AddRange(ItemsOf(type));
            return null;
        }

        if (kind == NodeKind.Opaque)
            return null;

        if (_names.Reference(type) is not { } reference)
        {
            problem = "it holds a type that generated code can't name. Make that type internal rather than private.";
            return null;
        }

        var key = TypeNames.InMetadata(type);
        var displayName = type.ToDisplayString();
        if (kind == NodeKind.Leaf)
            return new ShapeModel.Leaf(key, displayName, reference);

        EntryTypes? entries = null;
        var (keyType, valueType) = kind == NodeKind.Dictionary ? EntryTypesOf(type) : default;
        if (kind == NodeKind.Dictionary && !TypeTraits.HasEntriesShouldlyCanRead(type))
        {
            if (Named(keyType!) is not { } namedKey || Named(valueType!) is not { } namedValue)
            {
                problem = "its keys or values are of a type that generated code can't name. Make that type internal, or implement IDictionary.";
                return null;
            }

            entries = new(namedKey, namedValue);
        }

        if (kind != NodeKind.Complex)
            reaches.AddRange(ItemsOf(type));

        if (MembersOf(type, kind, reaches, out problem) is not { } members)
            return null;

        var traits = TraitsOf(type, kind, definesEquality);
        return kind switch
        {
            NodeKind.Dictionary => new ShapeModel.Dictionary(key, displayName, reference, traits, ReferenceOrNull(keyType), ReferenceOrNull(valueType), entries, members),
            NodeKind.Set => new ShapeModel.Set(key, displayName, reference, traits, ReferenceOrNull(ItemTypeOf(type)), members),
            NodeKind.Sequence => new ShapeModel.Sequence(key, displayName, reference, traits, ReferenceOrNull(ItemTypeOf(type)), members),
            _ => new ShapeModel.Complex(key, displayName, reference, traits, members)
        };
    }

    private ShapeModel.Union? UnionOf(INamedTypeSymbol type, IPropertySymbol value, out string? problem)
    {
        if (_names.Reference(type) is { } reference && MemberOf(value, value.Type, isCompared: true) is { } member)
        {
            problem = null;
            return new(TypeNames.InMetadata(type), type.ToDisplayString(), reference, member);
        }

        problem = "it is a union that holds a type generated code can't name. Make that type internal rather than private.";
        return null;
    }

    /// <summary>
    /// Whether an interface or abstract type stands for the values held as it, whose own types are internal to .NET. A
    /// grouping is found by its interface. So is a value by the type it derives from: an <c>Encoding</c> is an
    /// <c>ASCIIEncodingSealed</c>.
    /// </summary>
    private static bool IsHeldAs(INamedTypeSymbol type, NodeKind kind) =>
        type.MetadataFullName() == "System.Linq.IGrouping`2" ||
        type.TypeKind == TypeKind.Class && kind == NodeKind.Leaf && TypeTraits.ShipsWithDotNet(type);

    private static ShapeTraits TraitsOf(INamedTypeSymbol type, NodeKind kind, bool definesEquality) =>
        (definesEquality ? ShapeTraits.DefinesEquality : ShapeTraits.None) |
        (TypeTraits.IsRecord(type) ? ShapeTraits.IsRecord : ShapeTraits.None) |
        (kind is NodeKind.Dictionary or NodeKind.Set && TypeTraits.KeepsAnOrder(type) ? ShapeTraits.KeepsAnOrder : ShapeTraits.None);

    private static IEnumerable<ITypeSymbol> ItemsOf(INamedTypeSymbol type) =>
        type.AllInterfaces.Prepend(type)
            .Where(candidate => candidate.MetadataFullName() == "System.Collections.Generic.IEnumerable`1")
            .Select(candidate => candidate.TypeArguments[0])
            .Concat(TypeTraits.IsMemoryOrSequence(type) ? [type.TypeArguments[0]] : Array.Empty<ITypeSymbol>());

    private static ITypeSymbol? ItemTypeOf(INamedTypeSymbol type) =>
        TypeTraits.FindInterface(type, "System.Collections.Generic.IEnumerable`1")?.TypeArguments[0] ??
        (TypeTraits.IsMemoryOrSequence(type) ? type.TypeArguments[0] : null);

    private static (ITypeSymbol? Key, ITypeSymbol? Value) EntryTypesOf(INamedTypeSymbol type)
    {
        var dictionary = TypeTraits.FindInterface(type, "System.Collections.Generic.IDictionary`2") ??
                         TypeTraits.FindInterface(type, "System.Collections.Generic.IReadOnlyDictionary`2");
        return (dictionary?.TypeArguments[0], dictionary?.TypeArguments[1]);
    }

    /// <summary>The members of a type. Null when one of them can't be read or looked up.</summary>
    private EquatableArray<MemberModel>? MembersOf(INamedTypeSymbol type, NodeKind kind, List<ITypeSymbol> reaches, out string? problem)
    {
        problem = null;

        // A tuple's symbol has the names given to its items too, and past seven items it hides the tuple the rest are in.
        if (TypeTraits.IsTuple(type) && type.IsValueType)
        {
            reaches.AddRange(type.TypeArguments);
            return type.TypeArguments.Select((item, i) => ItemOfTuple(type, i == 7 ? "Rest" : "Item" + (i + 1), item)).ToEquatableArray();
        }

        var compared = kind == NodeKind.Complex ? null : TypeTraits.ComparedMembersOfCollection(type);
        var members = new List<MemberModel>();
        foreach (var symbol in TypeTraits.MembersOf(type))
        {
            var memberType = symbol is IPropertySymbol property ? property.Type : ((IFieldSymbol)symbol).Type;
            var isCompared = compared is null || compared.Contains(symbol.Name);
            if (isCompared)
                reaches.Add(memberType);

            if (MemberOf(symbol, memberType, isCompared) is not { } member)
            {
                problem = $"it holds an anonymous type, and generated code can't read its member '{symbol.Name}'.";
                return null;
            }

            members.Add(member);
        }

        return members.ToEquatableArray();
    }

    // The caller could refer to the tuple's type, so when it can't be written it can be looked up.
    private MemberModel ItemOfTuple(INamedTypeSymbol tuple, string name, ITypeSymbol item) =>
        _names.Writable(tuple) is { } writable
            ? new MemberModel.Read(name, writable, _names.Reference(item))
            : new MemberModel.LookedUp(name, _names.Reference(tuple)!, IsField: true);

    private MemberModel? MemberOf(ISymbol member, ITypeSymbol type, bool isCompared)
    {
        var getter = (member as IPropertySymbol)?.GetMethod;
        var isUntrimmable = getter is not null && (IsUntrimmable(member) || IsUntrimmable(getter));

        if (CanBeRead(member, getter, type) && _names.Writable(member.ContainingType) is { } writable)
            return new MemberModel.Read(member.Name, writable, _names.Reference(type), isCompared, isUntrimmable);

        // Trimming doesn't understand a member looked up on a type that is only known by example.
        return _names.Reference(member.ContainingType) is { } declaring and not TypeReference.ByExample
            ? new MemberModel.LookedUp(member.MetadataName, declaring, member is IFieldSymbol, isCompared, isUntrimmable)
            : null;
    }

    private bool CanBeRead(ISymbol member, IMethodSymbol? getter, ITypeSymbol type) =>
        type.TypeKind is not (TypeKind.Pointer or TypeKind.FunctionPointer) &&
        !TypeNames.IsObsoleteAsError(member) &&
        (getter is null || _compilation.IsSymbolAccessibleWithin(getter, _compilation.Assembly) && !TypeNames.IsObsoleteAsError(getter));

    private TypeReference.Named? Named(ITypeSymbol type) =>
        _names.Writable(type) as TypeReference.Named;

    private TypeReference? ReferenceOrNull(ITypeSymbol? type) =>
        type is null ? null : _names.Reference(type);

    private static bool IsUntrimmable(ISymbol member) =>
        TypeTraits.HasAttribute(member, "System.Diagnostics.CodeAnalysis.RequiresUnreferencedCodeAttribute") ||
        TypeTraits.HasAttribute(member, "System.Diagnostics.CodeAnalysis.RequiresDynamicCodeAttribute");
}
