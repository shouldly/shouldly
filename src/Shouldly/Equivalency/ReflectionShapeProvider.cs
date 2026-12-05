using System.Collections.Concurrent;

namespace Shouldly.Equivalency;

/// <summary>
/// The in-box, reflection-based shape provider. All reflection over user types is contained
/// here; the engine itself only consumes <see cref="EquivalencyTypeShape"/>.
/// </summary>
internal sealed class ReflectionShapeProvider : IEquivalencyShapeProvider
{
    public static readonly ReflectionShapeProvider Instance = new();

    private readonly ConcurrentDictionary<Type, EquivalencyTypeShape> _cache = new();

    private ReflectionShapeProvider()
    {
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026",
        Justification = "This provider is only constructed while the Shouldly.Equivalency.IsReflectionEnabledByDefault feature switch is on. " +
                        "Trimmed publishes that disable the switch remove it entirely; see EquivalencyShapes.")]
    public EquivalencyTypeShape GetShape(Type type, Type? declaredType = null) =>
        _cache.GetOrAdd(type, static t => CreateShape(t));

    [RequiresUnreferencedCode("Reflects over the fields, properties, and interfaces of arbitrary types.")]
    private static EquivalencyTypeShape CreateShape(Type type)
    {
        var kind = GetKind(type);

        Type? elementType = null;
        Type? keyType = null;
        Type? valueType = null;
        PropertyInfo? kvpKeyProperty = null;
        PropertyInfo? kvpValueProperty = null;
        Func<object, IEnumerable>? elementsAccessor = null;
        MethodInfo? kvpGetEnumerator = null;
        PropertyInfo? kvpCurrentProperty = null;
        IReadOnlyList<EquivalencyMemberShape> members = [];
        IReadOnlyList<EquivalencyMemberShape> allMembers = [];

        switch (kind)
        {
            case EquivalencyNodeKind.Dictionary:
                var dictionaryInterface =
                    FindGenericInterface(type, typeof(IDictionary<,>)) ??
                    FindGenericInterface(type, typeof(IReadOnlyDictionary<,>));
                if (dictionaryInterface != null)
                {
                    var arguments = dictionaryInterface.GetGenericArguments();
                    keyType = arguments[0];
                    valueType = arguments[1];

                    // The already-constructed KeyValuePair<K,V> type comes from the dictionary's own
                    // IEnumerable<KeyValuePair<K,V>> interface rather than the first IEnumerable<> on the
                    // concrete type, avoiding MakeGenericType (not AOT-safe) and handling types that
                    // implement multiple IEnumerable<T> interfaces (e.g. Regex's GroupCollection).
                    var kvpEnumerable = FindKeyValuePairEnumerableInterface(dictionaryInterface);
                    var kvpType = kvpEnumerable?.GetGenericArguments()[0];
                    if (kvpType is { IsGenericType: true } && kvpType.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
                    {
                        kvpKeyProperty = kvpType.GetProperty(nameof(KeyValuePair<int, int>.Key));
                        kvpValueProperty = kvpType.GetProperty(nameof(KeyValuePair<int, int>.Value));
                        kvpGetEnumerator = kvpEnumerable!.GetMethod(nameof(IEnumerable<object>.GetEnumerator));
                        kvpCurrentProperty = kvpGetEnumerator?.ReturnType.GetProperty(nameof(IEnumerator<object>.Current));
                    }
                }

                allMembers = CreateMembers(type);
                members = CreateCollectionMembers(type, allMembers);
                break;

            case EquivalencyNodeKind.Set:
            case EquivalencyNodeKind.Sequence:
                elementType = type.IsArray
                    ? type.GetElementType()
                    : TypeExtensions.IsMemoryOrSequence(type)
                        ? type.GetGenericArguments()[0]
                        : FindGenericInterface(type, typeof(IEnumerable<>))?.GetGenericArguments()[0];
                elementsAccessor = TypeExtensions.GetNonEnumerableElementsAccessor(type);
                allMembers = CreateMembers(type);
                members = CreateCollectionMembers(type, allMembers);
                break;

            case EquivalencyNodeKind.Complex:
                allMembers = members = CreateMembers(type);
                break;
        }

        var keepsAnOrder = kind is EquivalencyNodeKind.Dictionary or EquivalencyNodeKind.Set && Internals.UnorderedCollection.KeepsAnOrder(type);
        return new ReflectionTypeShape(type, kind, keepsAnOrder, DefinesEquality(type), IsRecord(type), members, allMembers, elementType, keyType, valueType, kvpKeyProperty, kvpValueProperty, elementsAccessor, kvpGetEnumerator, kvpCurrentProperty);
    }

    [RequiresUnreferencedCode("Reflects over the interfaces of arbitrary types.")]
    private static EquivalencyNodeKind GetKind(Type type)
    {
        if (IsLeaf(type))
            return EquivalencyNodeKind.Leaf;

        if (typeof(IDictionary).IsAssignableFrom(type)
            || FindGenericInterface(type, typeof(IDictionary<,>)) != null
            || FindGenericInterface(type, typeof(IReadOnlyDictionary<,>)) != null)
            return EquivalencyNodeKind.Dictionary;

        if (Internals.UnorderedCollection.IsKnownSet(type)
            || FindGenericInterface(type, typeof(ISet<>)) != null
            || FindGenericInterfaceByName(type, "System.Collections.Generic.IReadOnlySet`1") != null)
            return EquivalencyNodeKind.Set;

        if (typeof(IEnumerable).IsAssignableFrom(type) || TypeExtensions.IsMemoryOrSequence(type))
            return EquivalencyNodeKind.Sequence;

        if (IsOpaqueFrameworkType(type))
            return EquivalencyNodeKind.Opaque;

        if (DefinesEquality(type))
        {
            // A type that ships with .NET and defines its own equality is a value: a CultureInfo, an IPAddress, an
            // Encoding, a Complex. Its public members are views of that value, which can differ between equal values
            // (two equal CultureInfos), repeat one difference many times, or throw (IPAddress.ScopeId).
            if (IsFrameworkType(type))
                return EquivalencyNodeKind.Leaf;

            // A type with no public members has nothing to walk, and would only fail the vacuous-comparison guard.
            // Its own equality (NodaTime's Instant, a value object holding private state) is all there is to compare
            // it by. Ignoring Equals on a complex type keeps members from being hidden by a lenient Equals; with no
            // members, there is nothing for it to hide.
            if (CreateMembers(type).Count == 0)
                return EquivalencyNodeKind.Leaf;
        }

        return EquivalencyNodeKind.Complex;
    }

    /// <summary>
    /// Whether <paramref name="type"/> defines equality of its own, as <c>ShouldBe</c> reads it: it implements
    /// <see cref="IEquatable{T}"/> of itself or a base type, or it or a base type other than <see cref="object"/> or
    /// <see cref="System.ValueType"/> overrides <see cref="object.Equals(object)"/>. A struct's inherited
    /// field-by-field <c>Equals</c> doesn't count, and neither does the <c>Equals</c> of a type that <c>ShouldBe</c>
    /// compares by its contents instead: a tuple, whose <c>Equals</c> compares a collection-typed item by reference,
    /// and a <c>Memory&lt;T&gt;</c>, whose <c>Equals</c> compares which array it wraps.
    /// </summary>
    [RequiresUnreferencedCode("Reflects over the methods and interfaces of arbitrary types.")]
    private static bool DefinesEquality(Type type)
    {
        if (Internals.Tuples.ComparesItemByItem(type))
            return false;

        if (type.IsGenericType &&
            type.GetGenericTypeDefinition() is var definition &&
            (definition == typeof(Memory<>) || definition == typeof(ReadOnlyMemory<>)))
            return false;

        var equals = type.GetMethod(nameof(Equals), BindingFlags.Public | BindingFlags.Instance, null, [typeof(object)], null);
        if (equals?.DeclaringType is { } declaringType && declaringType != typeof(object) && declaringType != typeof(ValueType))
            return true;

        foreach (var candidate in type.GetInterfaces())
        {
            if (candidate.IsGenericType
                && candidate.GetGenericTypeDefinition() == typeof(IEquatable<>)
                && candidate.GetGenericArguments()[0].IsAssignableFrom(type))
                return true;
        }

        return false;
    }

    private static bool IsLeaf(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        if (type.IsPrimitive || type.IsEnum)
            return true;

        if (type == typeof(string)
            || type == typeof(decimal)
            || type == typeof(Guid)
            || type == typeof(DateTime)
            || type == typeof(DateTimeOffset)
            || type == typeof(TimeSpan)
            || type == typeof(Uri)
            || type == typeof(Version))
            return true;

#if NET8_0_OR_GREATER
        // JSON is compared as JSON, whole. Its members say little of it: a JsonElement's only its kind.
        if (Internals.JsonValues.IsJsonType(type))
            return true;
#endif

        // Reflection objects and delegates have well-defined identity semantics via Equals and
        // reflection-heavy object graphs; walking their members is never what the user wants.
        if (typeof(MemberInfo).IsAssignableFrom(type) || typeof(Delegate).IsAssignableFrom(type))
            return true;

        // Value-semantic System types that may not exist on every TFM Shouldly compiles against.
        return type.FullName is
            "System.DateOnly" or
            "System.TimeOnly" or
            "System.Half" or
            "System.Int128" or
            "System.UInt128" or
            "System.Text.Rune" or
            "System.Numerics.BigInteger";
    }

    /// <summary>
    /// Whether <paramref name="type"/> is a record class or record struct: its <c>Equals(T)</c>, the one
    /// <see cref="IEquatable{T}"/> of itself calls, is written by the compiler.
    /// </summary>
    [RequiresUnreferencedCode("Reflects over the methods of arbitrary types.")]
    private static bool IsRecord(Type type) =>
        type.GetMethod(nameof(Equals), BindingFlags.Public | BindingFlags.Instance, null, [type], null) is { } equals &&
        equals.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);

    [RequiresUnreferencedCode("Reflects over the interfaces of arbitrary types.")]
    private static Type? FindKeyValuePairEnumerableInterface(Type type)
    {
        foreach (var candidate in type.GetInterfaces())
        {
            if (candidate.IsGenericType
                && candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>)
                && candidate.GetGenericArguments()[0] is { IsGenericType: true } elementType
                && elementType.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
                return candidate;
        }

        return null;
    }

    [RequiresUnreferencedCode("Reflects over the interfaces of arbitrary types.")]
    private static Type? FindGenericInterface(Type type, Type genericDefinition)
    {
        if (type.IsInterface && type.IsGenericType && type.GetGenericTypeDefinition() == genericDefinition)
            return type;

        foreach (var candidate in type.GetInterfaces())
        {
            if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == genericDefinition)
                return candidate;
        }

        return null;
    }

    [RequiresUnreferencedCode("Reflects over the interfaces of arbitrary types.")]
    private static Type? FindGenericInterfaceByName(Type type, string genericDefinitionFullName)
    {
        if (type.IsInterface && type.IsGenericType && type.GetGenericTypeDefinition().FullName == genericDefinitionFullName)
            return type;

        foreach (var candidate in type.GetInterfaces())
        {
            if (candidate.IsGenericType && candidate.GetGenericTypeDefinition().FullName == genericDefinitionFullName)
                return candidate;
        }

        return null;
    }

    [RequiresUnreferencedCode("Reflects over the fields and properties of arbitrary types.")]
    private static IReadOnlyList<EquivalencyMemberShape> CreateMembers(Type type)
    {
        const BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.Instance;

        // Interfaces don't inherit members through GetProperties; flatten the hierarchy.
        var sources = type.IsInterface
            ? new[] { type }.Concat(type.GetInterfaces())
            : [type];

        var members = new List<EquivalencyMemberShape>();
        var byName = new Dictionary<string, MemberInfo>(StringComparer.Ordinal);

        foreach (var source in sources)
        {
            foreach (var field in source.GetFields(bindingFlags))
            {
                if (IsByRefLike(field.FieldType))
                    continue;

                AddMember(field, field.DeclaringType);
            }

            foreach (var property in source.GetProperties(bindingFlags))
            {
                if (property.GetIndexParameters().Length != 0 || !property.CanRead || IsByRefLike(property.PropertyType))
                    continue;

                AddMember(property, property.DeclaringType);
            }
        }

        return members;

        void AddMember(MemberInfo member, Type? declaringType)
        {
            if (byName.TryGetValue(member.Name, out var existing))
            {
                // A member can appear twice when shadowed with `new`; keep the most derived one.
                if (existing.DeclaringType != null && declaringType != null && existing.DeclaringType.IsAssignableFrom(declaringType))
                {
                    members[members.FindIndex(m => m.Name == member.Name)] = new ReflectionMemberShape(member);
                    byName[member.Name] = member;
                }

                return;
            }

            byName.Add(member.Name, member);
            members.Add(new ReflectionMemberShape(member));
        }
    }

    /// <summary>
    /// The state a collection type holds beyond its items (#1431): the members a type adds to the framework
    /// collection class it derives from, such as a <c>List&lt;T&gt;</c> subclass's total count, and a grouping's
    /// <c>Key</c>, which is state even though the framework declares it.
    /// <para>
    /// The framework base holds the items, so what a subclass adds is its own state. A member declared by a
    /// framework type (<c>List&lt;T&gt;.Capacity</c>, an array's <c>Length</c>) or named by a framework interface
    /// the type implements (<c>Count</c>, <c>SyncRoot</c>, <c>Keys</c>) is left out. A collection that implements
    /// the interfaces itself has no members here: nothing tells its state apart from how it holds its items or
    /// from views of them (a buffer's <c>Capacity</c>, a cons list's <c>Head</c> and <c>Tail</c>, a tree node's
    /// <c>Parent</c> and <c>Next</c>), and such getters can differ between equal collections, or throw.
    /// </para>
    /// </summary>
    [RequiresUnreferencedCode("Reflects over the interfaces of arbitrary types.")]
    private static IReadOnlyList<EquivalencyMemberShape> CreateCollectionMembers(Type type, IReadOnlyList<EquivalencyMemberShape> allMembers)
    {
        var isGrouping = FindGenericInterface(type, typeof(IGrouping<,>)) != null;
        var addsToFrameworkCollection = DerivesFromFrameworkCollection(type);
        if (!isGrouping && !addsToFrameworkCollection)
            return [];

        var interfaceMemberNames = new HashSet<string>(
            type.GetInterfaces()
                .Where(IsFrameworkType)
                .SelectMany(i => i.GetProperties().Select(p => p.Name)),
            StringComparer.Ordinal);

        return allMembers
            .Cast<ReflectionMemberShape>()
            .Where(member =>
                isGrouping && member.Name == nameof(IGrouping<int, int>.Key) ||
                addsToFrameworkCollection && !member.IsDeclaredByFrameworkType && !interfaceMemberNames.Contains(member.Name))
            .ToList<EquivalencyMemberShape>();
    }

    private static bool DerivesFromFrameworkCollection(Type type)
    {
        for (var baseType = type.BaseType; baseType != null; baseType = baseType.BaseType)
        {
            if (IsFrameworkType(baseType) && typeof(IEnumerable).IsAssignableFrom(baseType))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Framework types whose primary state is held behind indexers or methods rather than public properties, so
    /// member-wise comparison would compare only metadata (Capacity, Length, Options, Headers) and silently pass
    /// on differing contents, or throw on unsupported properties (such as Stream timeouts).
    /// </summary>
    private static bool IsOpaqueFrameworkType(Type type)
    {
        if (typeof(StringBuilder).IsAssignableFrom(type)
            || typeof(Regex).IsAssignableFrom(type)
            || typeof(TextWriter).IsAssignableFrom(type)
            || typeof(TextReader).IsAssignableFrom(type)
            || typeof(Stream).IsAssignableFrom(type))
            return true;

        // Matched by base-type name so Shouldly doesn't pull in System.Net.Http when the caller doesn't use it.
        for (var current = type; current != null; current = current.BaseType)
        {
            if (current.FullName == "System.Net.Http.HttpContent")
                return true;
        }

        return false;
    }

    /// <summary>
    /// Whether a member's type is a <c>ref struct</c> (including a <c>ref</c>-returning property whose element type
    /// is a <c>ref struct</c>), which cannot be boxed by reflection and would throw <see cref="NotSupportedException"/>.
    /// </summary>
    private static bool IsByRefLike(Type type)
    {
        if (type.IsByRef)
            type = type.GetElementType()!;

#if NET8_0_OR_GREATER
        return type.IsByRefLike;
#else
        if (type.FullName is "System.TypedReference" or "System.ArgIterator" or "System.RuntimeArgumentHandle")
            return true;

        foreach (var attribute in CustomAttributeData.GetCustomAttributes(type))
        {
            if (attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsByRefLikeAttribute")
                return true;
        }

        return false;
#endif
    }

    /// <summary>A type that ships with .NET itself, as opposed to one from the user or a third-party library.</summary>
    private static bool IsFrameworkType(Type type) =>
        type.Assembly.GetName().Name is { } name
        && (name is "mscorlib" or "netstandard" or "System" || name.StartsWith("System.", StringComparison.Ordinal));

    private sealed class ReflectionTypeShape : EquivalencyTypeShape
    {
        private readonly IReadOnlyList<EquivalencyMemberShape> _members;
        private readonly IReadOnlyList<EquivalencyMemberShape> _allMembers;
        private readonly PropertyInfo? _kvpKeyProperty;
        private readonly PropertyInfo? _kvpValueProperty;
        private readonly Func<object, IEnumerable>? _elementsAccessor;
        private readonly MethodInfo? _kvpGetEnumerator;
        private readonly PropertyInfo? _kvpCurrentProperty;

        public ReflectionTypeShape(
            Type type,
            EquivalencyNodeKind kind,
            bool keepsAnOrder,
            bool definesEquality,
            bool isRecord,
            IReadOnlyList<EquivalencyMemberShape> members,
            IReadOnlyList<EquivalencyMemberShape> allMembers,
            Type? elementType,
            Type? keyType,
            Type? valueType,
            PropertyInfo? kvpKeyProperty,
            PropertyInfo? kvpValueProperty,
            Func<object, IEnumerable>? elementsAccessor,
            MethodInfo? kvpGetEnumerator,
            PropertyInfo? kvpCurrentProperty)
        {
            Type = type;
            Kind = kind;
            KeepsAnOrder = keepsAnOrder;
            DefinesEquality = definesEquality;
            IsRecord = isRecord;
            _members = members;
            _allMembers = allMembers;
            ElementType = elementType;
            KeyType = keyType;
            ValueType = valueType;
            _kvpKeyProperty = kvpKeyProperty;
            _kvpValueProperty = kvpValueProperty;
            _elementsAccessor = elementsAccessor;
            _kvpGetEnumerator = kvpGetEnumerator;
            _kvpCurrentProperty = kvpCurrentProperty;
        }

        public override Type Type { get; }

        public override EquivalencyNodeKind Kind { get; }

        public override bool KeepsAnOrder { get; }

        public override bool DefinesEquality { get; }

        public override bool IsRecord { get; }

        public override IReadOnlyList<EquivalencyMemberShape> Members => _members;

        public override Type? ElementType { get; }

        public override Type? KeyType { get; }

        public override Type? ValueType { get; }

        public override EquivalencyMemberShape? FindMember(string name)
        {
            foreach (var member in _allMembers)
            {
                if (string.Equals(member.Name, name, StringComparison.Ordinal))
                    return member;
            }

            return null;
        }

        public override IEnumerable<KeyValuePair<object?, object?>> GetEntries(object instance)
        {
            if (instance is IDictionary dictionary)
            {
                foreach (DictionaryEntry entry in dictionary)
                    yield return new(entry.Key, entry.Value);

                yield break;
            }

            if (_kvpKeyProperty == null || _kvpValueProperty == null)
                throw new InvalidOperationException($"Cannot enumerate entries of dictionary type {Type.FullName}.");

            // Dispatch through IEnumerable<KeyValuePair<K,V>>.GetEnumerator() and IEnumerator<KeyValuePair<K,V>>.Current
            // so types whose non-generic IEnumerable/IEnumerator yields something else (such as Regex's GroupCollection,
            // whose enumerator implements both IEnumerator<Group> and IEnumerator<KeyValuePair<string, Group>>) still
            // yield their key/value entries.
            var enumerator = _kvpGetEnumerator != null
                ? (IEnumerator)_kvpGetEnumerator.Invoke(instance, null)!
                : ((IEnumerable)instance).GetEnumerator();
            try
            {
                while (enumerator.MoveNext())
                {
                    var pair = _kvpCurrentProperty != null
                        ? _kvpCurrentProperty.GetValue(enumerator)
                        : enumerator.Current;
                    yield return new(_kvpKeyProperty.GetValue(pair), _kvpValueProperty.GetValue(pair));
                }
            }
            finally
            {
                (enumerator as IDisposable)?.Dispose();
            }
        }

        public override IEnumerable GetElements(object instance) =>
            _elementsAccessor is not null
                ? _elementsAccessor(instance)
                : instance is IEnumerable enumerable
                    ? enumerable
                    : throw new InvalidOperationException($"Cannot enumerate elements of collection type {Type.FullName}.");
    }

    private sealed class ReflectionMemberShape : EquivalencyMemberShape
    {
        private readonly MemberInfo _member;

        public ReflectionMemberShape(MemberInfo member) =>
            _member = member;

        public override string Name => _member.Name;

        public bool IsDeclaredByFrameworkType => _member.DeclaringType is { } declaringType && IsFrameworkType(declaringType);

        public override Type DeclaredType => _member switch
        {
            PropertyInfo property => property.PropertyType,
            _ => ((FieldInfo)_member).FieldType,
        };

        public override object? GetValue(object instance) => _member switch
        {
            PropertyInfo property => property.GetValue(instance),
            _ => ((FieldInfo)_member).GetValue(instance),
        };
    }
}
