using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Shouldly.SourceGeneration.Reading;

internal enum NodeKind
{
    Leaf,
    Dictionary,
    Set,
    Sequence,
    Complex,
    Opaque
}

/// <summary>
/// What Shouldly's ReflectionShapeProvider, FrameworkTypes, TypeInspection and UnorderedCollection say of a type, said
/// of its symbol. The two have to agree: ShapeParityTests compares them, type by type.
/// </summary>
internal static class TypeTraits
{
    private static readonly HashSet<string> OpaqueTypes =
    [
        "System.Text.StringBuilder",
        "System.Text.RegularExpressions.Regex",
        "System.IO.TextWriter",
        "System.IO.TextReader",
        "System.IO.Stream",
        "System.Runtime.InteropServices.SafeHandle",
        "System.Runtime.InteropServices.CriticalHandle",
        "System.Net.Http.HttpContent"
    ];

    private static readonly HashSet<string> KnownSets =
    [
        "System.Collections.Generic.HashSet`1",
        "System.Collections.Generic.SortedSet`1",
        "System.Collections.Immutable.ImmutableHashSet`1",
        "System.Collections.Immutable.ImmutableSortedSet`1",
        "System.Collections.Frozen.FrozenSet`1"
    ];

    private static readonly HashSet<string> KnownToKeepAnOrder =
    [
        "System.Collections.Generic.SortedSet`1",
        "System.Collections.Generic.SortedDictionary`2",
        "System.Collections.Generic.SortedList`2",
        "System.Collections.SortedList",
        "System.Collections.Immutable.ImmutableSortedDictionary`2"
    ];

    public static bool IsBuiltInLeaf(ITypeSymbol type) =>
        type.TypeKind is TypeKind.Enum or TypeKind.Delegate ||
        type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_String
            or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16
            or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64
            or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_IntPtr or SpecialType.System_UIntPtr ||
        BasesOf(type).Any(current => current.MetadataFullName() is "System.Delegate" or "System.Reflection.MemberInfo"
            or "System.Text.Json.JsonElement" or "System.Text.Json.JsonDocument" or "System.Text.Json.Nodes.JsonNode");

    public static NodeKind KindOf(ITypeSymbol type, bool definesEquality)
    {
        if (IsBuiltInLeaf(type))
            return NodeKind.Leaf;

        if (HasEntriesShouldlyCanRead(type) ||
            Implements(type, "System.Collections.Generic.IDictionary`2") ||
            Implements(type, "System.Collections.Generic.IReadOnlyDictionary`2"))
            return NodeKind.Dictionary;

        if (BasesOf(type).Any(current => KnownSets.Contains(current.MetadataFullName())) ||
            Implements(type, "System.Collections.Generic.ISet`1") ||
            Implements(type, "System.Collections.Generic.IReadOnlySet`1"))
            return NodeKind.Set;

        if (IsEnumerable(type) || IsMemoryOrSequence(type))
            return NodeKind.Sequence;

        if (BasesOf(type).Any(current => OpaqueTypes.Contains(current.MetadataFullName())))
            return NodeKind.Opaque;

        if (definesEquality && (ShipsWithDotNet(type) || !MembersOf(type).Any()))
            return NodeKind.Leaf;

        return NodeKind.Complex;
    }

    /// <summary>
    /// Whether a dictionary's entries can be read without knowing the types of its keys and values. A
    /// <c>NameValueCollection</c> implements no dictionary interface, and enumerates only its keys.
    /// </summary>
    public static bool HasEntriesShouldlyCanRead(ITypeSymbol type) =>
        Implements(type, "System.Collections.IDictionary") ||
        BasesOf(type).Any(current => current.MetadataFullName() == "System.Collections.Specialized.NameValueCollection");

    public static bool DefinesEquality(ITypeSymbol type, Compilation compilation)
    {
        if (type.IsAnonymousType)
            return true;

        if (IsMemoryOrSequence(type) || IsTuple(type) ||
            type.MetadataFullName() is "System.Collections.DictionaryEntry" or "System.Collections.Generic.KeyValuePair`2")
            return false;

        return BasesOf(type)
                   .Where(current => current.SpecialType is not (SpecialType.System_Object or SpecialType.System_ValueType))
                   .Any(current => EqualsOf(current, parameter => parameter.SpecialType == SpecialType.System_Object) is not null) ||
               type.AllInterfaces.Any(candidate =>
                   candidate.MetadataFullName() == "System.IEquatable`1" && CanBeHeldAs(type, candidate.TypeArguments[0]));

        // As Type.IsAssignableFrom says it: by inheritance, or by the variance of an interface.
        bool CanBeHeldAs(ITypeSymbol value, ITypeSymbol target) =>
            compilation.ClassifyConversion(value, target) is { IsImplicit: true } conversion &&
            (conversion.IsIdentity || conversion.IsReference || conversion.IsBoxing);
    }

    /// <summary>Whether the compiler wrote the type's <c>Equals(T)</c> of itself.</summary>
    public static bool IsRecord(ITypeSymbol type) =>
        EqualsOf(type, parameter => SymbolEqualityComparer.Default.Equals(parameter, type)) is { } equals &&
        (equals.IsImplicitlyDeclared || HasAttribute(equals, "System.Runtime.CompilerServices.CompilerGeneratedAttribute"));

    public static bool KeepsAnOrder(ITypeSymbol type) =>
        !BasesOf(type).Any(current => current.MetadataFullName() == "System.Text.Json.Nodes.JsonObject") &&
        (BasesOf(type).Any(current => KnownToKeepAnOrder.Contains(current.MetadataFullName())) ||
         Implements(type, "System.Collections.IList") ||
         Implements(type, "System.Collections.Specialized.IOrderedDictionary") ||
         Implements(type, "System.Collections.Generic.IList`1") ||
         Implements(type, "System.Collections.Generic.IReadOnlyList`1"));

    /// <summary>
    /// The property that says what a C# 15 union holds, as Shouldly's Unions finds it. Null for a type that isn't one.
    /// </summary>
    public static IPropertySymbol? FindValueOfUnion(INamedTypeSymbol type)
    {
        // The compiler adds the attribute to a union declaration only as it writes it out, but does say that it
        // implements the interface. A hand-written union has the attribute, and needn't implement the interface.
        var union = FindInterface(type, "System.Runtime.CompilerServices.IUnion");
        if (type.TypeKind == TypeKind.Interface || union is null && !HasAttribute(type, "System.Runtime.CompilerServices.UnionAttribute"))
            return null;

        return (MemberProviderOf(type) is { } provider ? WithInherited(provider).Select(ValueOf).FirstOrDefault(value => value is not null) : null) ??
               BasesOf(type).Select(ValueOf).FirstOrDefault(value => value is not null) ??
               ValueOf(union);

        static IPropertySymbol? ValueOf(ITypeSymbol? provider) =>
            provider?.GetMembers("Value").OfType<IPropertySymbol>().FirstOrDefault(property =>
                property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, Parameters.Length: 0, GetMethod: not null, Type.SpecialType: SpecialType.System_Object });
    }

    /// <summary>
    /// The types a union can hold: those it can be made from, with a constructor or, when it nests an interface that
    /// stands in for its own members, with that interface's <c>Create</c> methods.
    /// </summary>
    public static IEnumerable<ITypeSymbol> CaseTypesOf(INamedTypeSymbol type) =>
        (MemberProviderOf(type) is { } provider
            ? WithInherited(provider).SelectMany(source => source.GetMembers("Create")).OfType<IMethodSymbol>().Where(method => method.IsStatic)
            : type.InstanceConstructors)
        .Where(method => method is { DeclaredAccessibility: Accessibility.Public, Parameters: [{ RefKind: RefKind.None or RefKind.In }] })
        .Select(method => method.Parameters[0].Type);

    private static IEnumerable<INamedTypeSymbol> WithInherited(INamedTypeSymbol @interface) =>
        @interface.AllInterfaces.Prepend(@interface);

    private static INamedTypeSymbol? MemberProviderOf(INamedTypeSymbol type) =>
        type.AllInterfaces.FirstOrDefault(candidate =>
            candidate.Name == "IUnionMembers" && SymbolEqualityComparer.Default.Equals(candidate.ContainingType, type));

    /// <summary>
    /// The public fields and readable properties of a type, in the order reflection gives them: fields first, and
    /// within each the most derived type's first. Of two with one name, the most derived.
    /// </summary>
    public static IEnumerable<ISymbol> MembersOf(ITypeSymbol type)
    {
        var sources = type.TypeKind == TypeKind.Interface
            ? new[] { type }.Concat(type.AllInterfaces).ToList()
            : BasesOf(type).ToList();

        var names = new Dictionary<string, int>(StringComparer.Ordinal);
        var members = new List<ISymbol>();
        foreach (var source in sources)
        {
            foreach (var field in source.GetMembers().OfType<IFieldSymbol>())
            {
                if (field is { DeclaredAccessibility: Accessibility.Public, IsStatic: false } && !field.Type.IsRefLikeType)
                    Add(field);
            }
        }

        var overridden = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            foreach (var property in source.GetMembers().OfType<IPropertySymbol>())
            {
                // An override that only sets hides the getter it inherits from reflection.
                if (property is not { DeclaredAccessibility: Accessibility.Public, IsStatic: false, Parameters.Length: 0 } ||
                    overridden.Contains(property.Name))
                    continue;

                if (property.IsOverride)
                    overridden.Add(property.Name);
                if (property.GetMethod is not null && !property.Type.IsRefLikeType)
                    Add(property);
            }
        }

        return members;

        void Add(ISymbol member)
        {
            if (!names.TryGetValue(member.Name, out var index))
            {
                names.Add(member.Name, members.Count);
                members.Add(member);
            }
            else if (IsAssignableTo(member.ContainingType, members[index].ContainingType))
            {
                members[index] = member;
            }
        }
    }

    /// <summary>
    /// The names of the members a collection type is compared by beyond its items: the ones it adds to a framework
    /// collection it derives from, and a grouping's key.
    /// </summary>
    public static HashSet<string> ComparedMembersOfCollection(ITypeSymbol type)
    {
        var isGrouping = Implements(type, "System.Linq.IGrouping`2");
        var addsToFrameworkCollection = BasesOf(type).Skip(1).Any(current => ShipsWithDotNet(current) && IsEnumerable(current));
        if (!isGrouping && !addsToFrameworkCollection)
            return [];

        var interfaceMembers = new HashSet<string>(
            type.AllInterfaces.Where(ShipsWithDotNet).SelectMany(i => i.GetMembers().OfType<IPropertySymbol>()).Select(property => property.MetadataName),
            StringComparer.Ordinal);

        return new(
            MembersOf(type)
                .Where(member =>
                    isGrouping && member.Name == "Key" ||
                    addsToFrameworkCollection && !ShipsWithDotNet(member.ContainingType) && !interfaceMembers.Contains(member.Name))
                .Select(member => member.Name),
            StringComparer.Ordinal);
    }

    public static bool ShipsWithDotNet(ITypeSymbol type) =>
        type.ContainingAssembly?.Name is { } name &&
        (name is "mscorlib" or "netstandard" or "System" || name.StartsWith("System.", StringComparison.Ordinal));

    public static bool IsEnumerable(ITypeSymbol type) =>
        type.TypeKind == TypeKind.Array || Implements(type, "System.Collections.IEnumerable");

    public static bool IsMemoryOrSequence(ITypeSymbol type) =>
        type.MetadataFullName() is "System.Memory`1" or "System.ReadOnlyMemory`1" or "System.Buffers.ReadOnlySequence`1";

    public static bool IsTuple(ITypeSymbol type) =>
        type is INamedTypeSymbol { IsGenericType: true } &&
        type.MetadataFullName() is var name &&
        (name.StartsWith("System.ValueTuple`", StringComparison.Ordinal) || name.StartsWith("System.Tuple`", StringComparison.Ordinal));

    /// <summary>The first interface of a type, or the type itself, with this definition.</summary>
    public static INamedTypeSymbol? FindInterface(ITypeSymbol type, string metadataName) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Interface } named && named.MetadataFullName() == metadataName
            ? named
            : type.AllInterfaces.FirstOrDefault(candidate => candidate.MetadataFullName() == metadataName);

    public static bool Implements(ITypeSymbol type, string metadataName) => FindInterface(type, metadataName) is not null;

    public static bool HasAttribute(ISymbol symbol, string name) =>
        symbol.GetAttributes().Any(attribute => attribute.AttributeClass?.MetadataFullName() == name);

    /// <summary>The type's full name in metadata, without type arguments: <c>System.Collections.Generic.List`1</c>.</summary>
    public static string MetadataFullName(this ITypeSymbol type)
    {
        if (type.ContainingType is { } containing)
            return containing.MetadataFullName() + "+" + type.MetadataName;

        return type.ContainingNamespace is { IsGlobalNamespace: false } @namespace
            ? @namespace.ToDisplayString(NamespaceFormat) + "." + type.MetadataName
            : type.MetadataName;
    }

    private static readonly SymbolDisplayFormat NamespaceFormat = new(typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces);

    private static IMethodSymbol? EqualsOf(ITypeSymbol type, Func<ITypeSymbol, bool> isParameter) =>
        type.GetMembers("Equals").OfType<IMethodSymbol>().FirstOrDefault(method =>
            method is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, Parameters: [{ RefKind: RefKind.None }], Arity: 0 } &&
            isParameter(method.Parameters[0].Type));

    private static bool IsAssignableTo(ITypeSymbol type, ITypeSymbol target) =>
        target.SpecialType == SpecialType.System_Object ||
        BasesOf(type).Concat(type.AllInterfaces).Any(candidate => SymbolEqualityComparer.Default.Equals(candidate, target));

    private static IEnumerable<ITypeSymbol> BasesOf(ITypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
            yield return current;
    }
}
