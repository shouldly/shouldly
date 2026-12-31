using System.ComponentModel;

namespace Shouldly.Equivalency;

/// <summary>
/// Where the code that Shouldly.SourceGeneration generates registers its shapes. Not meant to be called
/// from anywhere else. Generated code is compiled into other assemblies, so a member here can be added to but not
/// changed or removed.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class EquivalencyShapeRegistry
{
    /// <summary>Registers a type that is compared as one value.</summary>
    public static void AddLeaf(Type type) =>
        Add(type, EquivalencyNodeKind.Leaf, EquivalencyShapeTraits.DefinesEquality);

    /// <summary>Registers a type that is compared member by member.</summary>
    public static void AddComplex(Type type, EquivalencyShapeTraits traits, params EquivalencyShapeMember[] members) =>
        Add(type, EquivalencyNodeKind.Complex, traits, members);

    /// <summary>Registers a collection type.</summary>
    public static void AddSequence(Type type, EquivalencyShapeTraits traits, Type? elementType, params EquivalencyShapeMember[] members) =>
        Add(type, EquivalencyNodeKind.Sequence, traits, members, elementType);

    /// <summary>Registers a set type.</summary>
    public static void AddSet(Type type, EquivalencyShapeTraits traits, Type? elementType, params EquivalencyShapeMember[] members) =>
        Add(type, EquivalencyNodeKind.Set, traits, members, elementType);

    /// <summary>
    /// Registers a dictionary type. <paramref name="getEntries"/> is needed when it doesn't implement
    /// <see cref="IDictionary"/> or derive from <see cref="System.Collections.Specialized.NameValueCollection"/>.
    /// </summary>
    public static void AddDictionary(
        Type type,
        EquivalencyShapeTraits traits,
        Type? keyType,
        Type? valueType,
        Func<object, IEnumerable<KeyValuePair<object?, object?>>>? getEntries,
        params EquivalencyShapeMember[] members) =>
        Add(type, EquivalencyNodeKind.Dictionary, traits, members, keyType: keyType, valueType: valueType, getEntries: getEntries);

    /// <summary>
    /// Registers a union, which has no shape of its own, as it is compared by what it holds. Every assertion reads it
    /// this way, not only <c>ShouldBeEquivalentTo</c>.
    /// </summary>
    public static void AddUnion(Type type, EquivalencyShapeMember value) =>
        Internals.Unions.Register(type, value.GetValue);

    /// <summary>The entries of a dictionary, read without reflection, for <see cref="AddDictionary"/>.</summary>
    public static IEnumerable<KeyValuePair<object?, object?>> ReadEntries<TKey, TValue>(object dictionary) =>
        ((IEnumerable<KeyValuePair<TKey, TValue>>)dictionary).Select(entry => new KeyValuePair<object?, object?>(entry.Key, entry.Value));

    private static void Add(
        Type type,
        EquivalencyNodeKind kind,
        EquivalencyShapeTraits traits,
        EquivalencyShapeMember[]? members = null,
        Type? elementType = null,
        Type? keyType = null,
        Type? valueType = null,
        Func<object, IEnumerable<KeyValuePair<object?, object?>>>? getEntries = null) =>
        RegisteredShapeProvider.Instance.Add(new(type, kind, traits, members ?? [], elementType, keyType, valueType, getEntries));
}

/// <summary>What <see cref="EquivalencyShapeRegistry"/> is told of a type beyond its members.</summary>
[Flags]
[EditorBrowsable(EditorBrowsableState.Never)]
public enum EquivalencyShapeTraits
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>The type defines equality of its own.</summary>
    DefinesEquality = 1,

    /// <summary>The type is a record, with the equality the compiler writes.</summary>
    IsRecord = 2,

    /// <summary>The type is a dictionary or set that keeps an order of its own.</summary>
    KeepsAnOrder = 4,
}

/// <summary>A readable member of a type registered with <see cref="EquivalencyShapeRegistry"/>.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class EquivalencyShapeMember
{
    /// <summary>A member that generated code can read.</summary>
    public EquivalencyShapeMember(string name, Type declaredType, Func<object, object?> getValue, bool isCompared = true)
    {
        Name = name;
        DeclaredType = declaredType;
        GetValue = getValue;
        IsCompared = isCompared;
    }

    /// <summary>
    /// A property that generated code can't name, as it or its type is private. The generated code finds it with a
    /// constant type name and member name, which keeps it from being trimmed.
    /// </summary>
    public EquivalencyShapeMember(PropertyInfo property, bool isCompared = true)
        : this(property.Name, property.PropertyType, property.GetValue, isCompared)
    {
    }

    /// <summary>A field that generated code can't name (see the constructor for a property).</summary>
    public EquivalencyShapeMember(FieldInfo field, bool isCompared = true)
        : this(field.Name, field.FieldType, field.GetValue, isCompared)
    {
    }

    internal string Name { get; }

    internal Type DeclaredType { get; }

    internal Func<object, object?> GetValue { get; }

    /// <summary>
    /// False for a member that a collection type isn't compared by, such as its <c>Count</c>, which an expectation of
    /// another type can still ask for.
    /// </summary>
    internal bool IsCompared { get; }
}
