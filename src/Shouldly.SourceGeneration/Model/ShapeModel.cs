namespace Shouldly.SourceGeneration.Model;

/// <summary>What the generated code registers for one type.</summary>
/// <param name="Key">Tells the type apart from others, whatever its tuple names or nullable annotations.</param>
/// <param name="DisplayName">For people who read the generated code.</param>
internal abstract record ShapeModel(
    string Key,
    string DisplayName,
    TypeReference Type,
    ShapeTraits Traits,
    EquatableArray<MemberModel> Members)
{
    /// <summary>A value that is compared with <c>Equals</c>.</summary>
    public sealed record Leaf(string Key, string DisplayName, TypeReference Type)
        : ShapeModel(Key, DisplayName, Type, ShapeTraits.None, []);

    /// <summary>An object that is compared by its members.</summary>
    public sealed record Complex(string Key, string DisplayName, TypeReference Type, ShapeTraits Traits, EquatableArray<MemberModel> Members)
        : ShapeModel(Key, DisplayName, Type, Traits, Members);

    /// <param name="ItemType">Null when the type doesn't say, or generated code can't refer to it.</param>
    public sealed record Sequence(string Key, string DisplayName, TypeReference Type, ShapeTraits Traits, TypeReference? ItemType, EquatableArray<MemberModel> Members)
        : ShapeModel(Key, DisplayName, Type, Traits, Members);

    /// <param name="ItemType">Null when the type doesn't say, or generated code can't refer to it.</param>
    public sealed record Set(string Key, string DisplayName, TypeReference Type, ShapeTraits Traits, TypeReference? ItemType, EquatableArray<MemberModel> Members)
        : ShapeModel(Key, DisplayName, Type, Traits, Members);

    /// <param name="Entries">The types to read the entries as. Null for an <c>IDictionary</c>, which needs none.</param>
    public sealed record Dictionary(
        string Key,
        string DisplayName,
        TypeReference Type,
        ShapeTraits Traits,
        TypeReference? KeyType,
        TypeReference? ValueType,
        EntryTypes? Entries,
        EquatableArray<MemberModel> Members)
        : ShapeModel(Key, DisplayName, Type, Traits, Members);

    /// <summary>A C# 15 union, which is compared by what it holds.</summary>
    /// <param name="Value">The member that says what that is.</param>
    public sealed record Union(string Key, string DisplayName, TypeReference Type, MemberModel Value)
        : ShapeModel(Key, DisplayName, Type, ShapeTraits.None, [Value]);
}

internal sealed record EntryTypes(TypeReference.Named Key, TypeReference.Named Value);

/// <summary>The same as Shouldly's EquivalencyShapeTraits, by name.</summary>
[Flags]
internal enum ShapeTraits
{
    None = 0,
    DefinesEquality = 1,
    IsRecord = 2,
    KeepsAnOrder = 4
}

/// <param name="IsCompared">False for a member that a collection isn't compared by, such as its <c>Count</c>.</param>
/// <param name="IsUntrimmable">Whether it is marked as unsafe to trim, such as <c>Exception.TargetSite</c>.</param>
internal abstract record MemberModel(string Name, bool IsCompared, bool IsUntrimmable)
{
    /// <summary>A member that generated code reads.</summary>
    /// <param name="ReadFrom">The type to cast the value to: the one that declares the member, where nothing hides it.</param>
    /// <param name="Type">Null when generated code can't refer to it.</param>
    public sealed record Read(string Name, TypeReference.Writable ReadFrom, TypeReference? Type, bool IsCompared = true, bool IsUntrimmable = false)
        : MemberModel(Name, IsCompared, IsUntrimmable);

    /// <summary>A member that generated code can't read, because it or its type is private, and finds by name instead.</summary>
    public sealed record LookedUp(string Name, TypeReference DeclaringType, bool IsField = false, bool IsCompared = true, bool IsUntrimmable = false)
        : MemberModel(Name, IsCompared, IsUntrimmable);
}
