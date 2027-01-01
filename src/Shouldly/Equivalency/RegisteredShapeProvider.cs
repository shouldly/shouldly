using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.Globalization;
using System.Net;
using System.Numerics;

namespace Shouldly.Equivalency;

/// <summary>
/// The shapes that generated code registered with <see cref="EquivalencyShapeRegistry"/>, and those of the .NET types
/// that need none. It never reflects over the members of a type, so it works in a trimmed or NativeAOT app.
/// </summary>
/// <remarks>
/// <para>
/// A collection that .NET or the compiler made (a <c>List&lt;T&gt;</c>, a LINQ iterator, the type behind a collection
/// expression) is no more than its items, and says through its interfaces how it holds them. So it can be shaped from
/// the type alone, without being registered, which matters because its type often can't be known ahead of time.
/// </para>
/// <para>
/// For any other type that wasn't registered the answer is null, and the assertion throws. It is never compared as
/// the type it is declared as, which could have fewer members.
/// </para>
/// </remarks>
internal sealed class RegisteredShapeProvider : IEquivalencyShapeProvider
{
    public static readonly RegisteredShapeProvider Instance = new();

    // .NET's common value types that IsBuiltInLeaf doesn't name, for one that turns up in an object-typed member. The
    // generator registers the ones it sees.
    private static readonly HashSet<Type> KnownValues =
    [
        typeof(decimal),
        typeof(Guid),
        typeof(DateTime),
        typeof(DateTimeOffset),
        typeof(TimeSpan),
        typeof(Uri),
        typeof(Version),
        typeof(BigInteger),
        typeof(CultureInfo),
        typeof(IPAddress),
        typeof(IPEndPoint),
        typeof(DnsEndPoint),
#if NET8_0_OR_GREATER
        typeof(DateOnly),
        typeof(TimeOnly),
        typeof(Half),
        typeof(Int128),
        typeof(UInt128),
        typeof(Index),
        typeof(Range),
#endif
    ];

    private readonly ConcurrentDictionary<Type, EquivalencyTypeShape> _registered = new();
    private readonly ConcurrentDictionary<Type, EquivalencyTypeShape> _unregistered = new();

    // A grouping's own type is internal to .NET, so its shape is registered for the IGrouping<TKey, TElement> it is.
    private readonly ConcurrentQueue<EquivalencyTypeShape> _groupings = new();

    private RegisteredShapeProvider()
    {
    }

    public void Add(RegisteredTypeShape shape)
    {
        // The same type can be registered by several assemblies, each with the same shape.
        if (_registered.TryAdd(shape.Type, shape) && shape.Type.IsInterface)
            _groupings.Enqueue(shape);
    }

    public ICollection<EquivalencyTypeShape> RegisteredShapes => _registered.Values;

    public EquivalencyTypeShape? GetRegisteredShape(Type type) =>
        _registered.TryGetValue(type, out var shape) ? shape : null;

    public EquivalencyTypeShape? GetShape(Type type, Type? declaredType = null)
    {
        if (_registered.TryGetValue(type, out var shape))
            return shape;

        if (IsGrouping(type))
            return _groupings.FirstOrDefault(grouping => grouping.Type.IsAssignableFrom(type));

        if (_unregistered.TryGetValue(type, out shape))
            return shape;

        // That there is none isn't kept, as an assembly loaded later may register the type it derives from.
        return CreateShape(type) is { } created ? _unregistered.GetOrAdd(type, created) : null;
    }

    private EquivalencyTypeShape? CreateShape(Type type)
    {
        if (FrameworkTypes.IsBuiltInLeaf(type) || IsFrameworkValue(type))
            return new RegisteredTypeShape(type, EquivalencyNodeKind.Leaf, EquivalencyShapeTraits.DefinesEquality);

        // It has no members, and the comparison says so.
        if (type == typeof(object))
            return new RegisteredTypeShape(type, EquivalencyNodeKind.Complex, EquivalencyShapeTraits.None, members: []);

        // What a Hashtable or a NameValueCollection holds, met when one is compared with a list.
        if (type == typeof(DictionaryEntry))
            return new RegisteredTypeShape(type, EquivalencyNodeKind.Complex, EquivalencyShapeTraits.None, EntryMembers);

        if (typeof(IEnumerable).IsAssignableFrom(type) || TypeExtensions.IsMemoryOrSequence(type))
            return IsNoMoreThanItsItems(type) ? CreateCollectionShape(type) : null;

        return FrameworkTypes.IsOpaque(type)
            ? new RegisteredTypeShape(type, EquivalencyNodeKind.Opaque, EquivalencyShapeTraits.None)
            : null;
    }

    // A type of .NET's own that derives from one of its values inherits that value's equality.
    private bool IsFrameworkValue(Type type)
    {
        if (!FrameworkTypes.ShipsWithDotNet(type))
            return false;

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (KnownValues.Contains(current) || _registered.TryGetValue(current, out var shape) && shape.Kind == EquivalencyNodeKind.Leaf)
                return true;
        }

        return false;
    }

    // An array's assembly is its element's. The compiler names the types it makes with a "<", which no other can have.
    private static bool IsNoMoreThanItsItems(Type type) =>
        type.IsArray || FrameworkTypes.ShipsWithDotNet(type) || type.Name.StartsWith("<", StringComparison.Ordinal);

    private static bool IsGrouping(Type type) =>
        type.Namespace == "System.Linq" && type.Name.Contains("Grouping") && FrameworkTypes.ShipsWithDotNet(type) && typeof(IEnumerable).IsAssignableFrom(type);

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Only .NET's own collections and the compiler's get here. Every dictionary and set among them that a test is likely to hold is recognized without its interfaces; for the rest, a missing interface means the items are compared in order, the stricter reading.")]
    private static RegisteredTypeShape? CreateCollectionShape(Type type)
    {
        var interfaces = type.GetInterfaces().Where(i => i.IsGenericType).ToList();

        if (typeof(IDictionary).IsAssignableFrom(type) || typeof(NameValueCollection).IsAssignableFrom(type))
        {
            var arguments = (Find(typeof(IDictionary<,>)) ?? Find(typeof(IReadOnlyDictionary<,>)))?.GetGenericArguments();
            return new(type, EquivalencyNodeKind.Dictionary, OrderOf(type), keyType: arguments?[0], valueType: arguments?[1]);
        }

        // Its entries can't be read without knowing the types of its keys and values.
        if (type == typeof(GroupCollection) || Find(typeof(IDictionary<,>)) is not null || Find(typeof(IReadOnlyDictionary<,>)) is not null)
            return null;

        var elementType =
            type.IsArray ? type.GetElementType() :
            TypeExtensions.IsMemoryOrSequence(type) ? type.GetGenericArguments()[0] :
            Find(typeof(IEnumerable<>))?.GetGenericArguments()[0];

        if (type.IsArray)
            return new(type, EquivalencyNodeKind.Sequence, EquivalencyShapeTraits.None, ArrayMembers, elementType);

        var isSet = Internals.UnorderedCollection.IsKnownSet(type)
                    || Find(typeof(ISet<>)) is not null
#if NET8_0_OR_GREATER
                    || Find(typeof(IReadOnlySet<>)) is not null
#endif
            ;
        return isSet
            ? new(type, EquivalencyNodeKind.Set, OrderOf(type), elementType: elementType)
            : new(type, EquivalencyNodeKind.Sequence, EquivalencyShapeTraits.None, elementType: elementType);

        Type? Find(Type definition) => interfaces.FirstOrDefault(i => i.GetGenericTypeDefinition() == definition);
    }

    private static readonly EquivalencyShapeMember[] ArrayMembers =
    [
        new(nameof(Array.Length), typeof(int), static o => ((Array)o).Length, isCompared: false),
        new(nameof(Array.LongLength), typeof(long), static o => ((Array)o).LongLength, isCompared: false),
        new(nameof(Array.Rank), typeof(int), static o => ((Array)o).Rank, isCompared: false),
        new(nameof(Array.SyncRoot), typeof(object), static o => ((Array)o).SyncRoot, isCompared: false),
        new(nameof(Array.IsReadOnly), typeof(bool), static o => ((Array)o).IsReadOnly, isCompared: false),
        new(nameof(Array.IsFixedSize), typeof(bool), static o => ((Array)o).IsFixedSize, isCompared: false),
        new(nameof(Array.IsSynchronized), typeof(bool), static o => ((Array)o).IsSynchronized, isCompared: false),
    ];

    private static readonly EquivalencyShapeMember[] EntryMembers =
    [
        new(nameof(DictionaryEntry.Key), typeof(object), static o => ((DictionaryEntry)o).Key),
        new(nameof(DictionaryEntry.Value), typeof(object), static o => ((DictionaryEntry)o).Value),
    ];

    private static EquivalencyShapeTraits OrderOf(Type type) =>
        Internals.UnorderedCollection.KeepsAnOrder(type) ? EquivalencyShapeTraits.KeepsAnOrder : EquivalencyShapeTraits.None;
}

/// <summary>A shape made of what generated code said of a type, or of what its interfaces do.</summary>
internal sealed class RegisteredTypeShape : EquivalencyTypeShape
{
    // Null when the type wasn't registered, and nothing is known of its members.
    private readonly EquivalencyMemberShape[]? _allMembers;
    private readonly Func<object, IEnumerable<KeyValuePair<object?, object?>>>? _getEntries;

    public RegisteredTypeShape(
        Type type,
        EquivalencyNodeKind kind,
        EquivalencyShapeTraits traits,
        EquivalencyShapeMember[]? members = null,
        Type? elementType = null,
        Type? keyType = null,
        Type? valueType = null,
        Func<object, IEnumerable<KeyValuePair<object?, object?>>>? getEntries = null)
    {
        Type = type;
        Kind = kind;
        KeepsAnOrder = (traits & EquivalencyShapeTraits.KeepsAnOrder) != 0;
        DefinesEquality = (traits & EquivalencyShapeTraits.DefinesEquality) != 0;
        IsRecord = (traits & EquivalencyShapeTraits.IsRecord) != 0;
        ElementType = elementType;
        KeyType = keyType;
        ValueType = valueType;
        _allMembers = members?.Select(member => (EquivalencyMemberShape)new RegisteredMemberShape(member)).ToArray();
        Members = members is null ? [] : _allMembers!.Where((_, index) => members[index].IsCompared).ToList();
        _getEntries = getEntries;
    }

    public override Type Type { get; }

    public override EquivalencyNodeKind Kind { get; }

    public override bool KeepsAnOrder { get; }

    public override bool DefinesEquality { get; }

    public override bool IsRecord { get; }

    public override IReadOnlyList<EquivalencyMemberShape> Members { get; }

    public override Type? ElementType { get; }

    public override Type? KeyType { get; }

    public override Type? ValueType { get; }

    public override EquivalencyMemberShape? FindMember(string name)
    {
        // Saying that a List<T> has no Count would be wrong.
        if (_allMembers is null && Kind is not EquivalencyNodeKind.Leaf)
            throw EquivalencyShapes.NoShapeFor(Type, $" to read '{name}' from");

        foreach (var member in _allMembers ?? [])
        {
            if (member.Name == name)
                return member;
        }

        return null;
    }

    public override IEnumerable<KeyValuePair<object?, object?>> GetEntries(object instance)
    {
        if (instance is NameValueCollection collection)
            return Internals.NameValueEntries.Of(collection).Select(entry => new KeyValuePair<object?, object?>(entry.Key, entry.Value));

        if (instance is IDictionary dictionary)
            return ReadEntries(dictionary);

        return _getEntries is not null
            ? _getEntries(instance)
            : throw new InvalidOperationException($"Cannot enumerate entries of dictionary type {Type.FullName}.");
    }

    private static IEnumerable<KeyValuePair<object?, object?>> ReadEntries(IDictionary dictionary)
    {
        foreach (DictionaryEntry entry in dictionary)
            yield return new(entry.Key, entry.Value);
    }

    private sealed class RegisteredMemberShape(EquivalencyShapeMember member) : EquivalencyMemberShape
    {
        public override string Name => member.Name;

        public override Type DeclaredType => member.DeclaredType;

        public override object? GetValue(object instance) => member.GetValue(instance);
    }
}
