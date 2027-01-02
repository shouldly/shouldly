using System.Collections.Concurrent;
using System.Collections.Specialized;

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
        var definesEquality = Internals.TypeInspection.DefinesEquality(type);
        var isRecord = Internals.TypeInspection.IsRecord(type);
        var kind = GetKind(type, definesEquality);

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
        return new ReflectionTypeShape(type, kind, keepsAnOrder, definesEquality, isRecord, members, allMembers, elementType, keyType, valueType, kvpKeyProperty, kvpValueProperty, elementsAccessor, kvpGetEnumerator, kvpCurrentProperty);
    }

    [RequiresUnreferencedCode("Reflects over the interfaces of arbitrary types.")]
    private static EquivalencyNodeKind GetKind(Type type, bool definesEquality)
    {
        if (FrameworkTypes.IsBuiltInLeaf(type))
            return EquivalencyNodeKind.Leaf;

        if (typeof(IDictionary).IsAssignableFrom(type)
            || typeof(NameValueCollection).IsAssignableFrom(type)
            || FindGenericInterface(type, typeof(IDictionary<,>)) != null
            || FindGenericInterface(type, typeof(IReadOnlyDictionary<,>)) != null)
            return EquivalencyNodeKind.Dictionary;

        if (Internals.UnorderedCollection.IsKnownSet(type)
            || FindGenericInterface(type, typeof(ISet<>)) != null
#if NET8_0_OR_GREATER
            || FindGenericInterface(type, typeof(IReadOnlySet<>)) != null
#endif
           )
            return EquivalencyNodeKind.Set;

        if (typeof(IEnumerable).IsAssignableFrom(type) || TypeExtensions.IsMemoryOrSequence(type))
            return EquivalencyNodeKind.Sequence;

        if (FrameworkTypes.IsOpaque(type))
            return EquivalencyNodeKind.Opaque;

        if (definesEquality)
        {
            // A type that ships with .NET and defines its own equality is a value: a Guid, a DateTime, a CultureInfo, an
            // IPAddress, an Encoding, a Uri, a Version, a MemberInfo. Its public members are views of that value, which can differ
            // between equal values (two equal CultureInfos), repeat one difference many times, or throw (IPAddress.ScopeId).
            if (FrameworkTypes.ShipsWithDotNet(type))
                return EquivalencyNodeKind.Leaf;

            // A type with no public members has nothing to walk, and would only fail the vacuous-comparison guard.
            // Its own equality (NodaTime's Instant, a value object holding private state) is all there is to compare
            // it by. Any other type, class or struct, is compared by its members: ignoring its Equals keeps members
            // from being hidden by a lenient Equals. With no members, there is nothing for it to hide.
            if (CreateMembers(type).Count == 0)
                return EquivalencyNodeKind.Leaf;
        }

        return EquivalencyNodeKind.Complex;
    }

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
                .Where(FrameworkTypes.ShipsWithDotNet)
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
            if (FrameworkTypes.ShipsWithDotNet(baseType) && typeof(IEnumerable).IsAssignableFrom(baseType))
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
            // Called for every member of every node. A foreach over the interface would allocate an enumerator each time.
            for (var i = 0; i < _allMembers.Count; i++)
            {
                if (string.Equals(_allMembers[i].Name, name, StringComparison.Ordinal))
                    return _allMembers[i];
            }

            return null;
        }

        public override IEnumerable<KeyValuePair<object?, object?>> GetEntries(object instance)
        {
            if (instance is NameValueCollection collection)
            {
                foreach (var entry in Internals.NameValueEntries.Of(collection))
                    yield return new(entry.Key, entry.Value);

                yield break;
            }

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
                : instance.TryGetEnumerable(out var enumerable)
                    ? enumerable
                    : throw new InvalidOperationException($"Cannot enumerate elements of collection type {Type.FullName}.");
    }

    private sealed class ReflectionMemberShape : EquivalencyMemberShape
    {
        private readonly MemberInfo _member;
        private readonly Type _declaredType;
        private readonly bool _canTryFastCompare;
        private Func<object, object?>? _compiledGetter;
        private ITypedMemberComparer? _typedComparer;
        private bool _getterCompiled;
        private bool _comparerCompiled;
        private int _accessCount;

        public ReflectionMemberShape(MemberInfo member)
        {
            _member = member;
            _declaredType = member switch
            {
                PropertyInfo property => property.PropertyType,
                _ => ((FieldInfo)member).FieldType,
            };
            _canTryFastCompare = IsDirectLeafType(_declaredType);
        }

        public override string Name => _member.Name;

        public bool IsDeclaredByFrameworkType => _member.DeclaringType is { } declaringType && FrameworkTypes.ShipsWithDotNet(declaringType);

        public override Type DeclaredType => _declaredType;

        public override object? GetValue(object instance)
        {
            if (_compiledGetter is { } getter)
                return InvokeCompiled(getter, instance);

            if (!_getterCompiled && ++_accessCount >= 2)
            {
                _getterCompiled = true;
                _compiledGetter = TryCompileGetter(_member);
                if (_compiledGetter is { } compiled)
                    return InvokeCompiled(compiled, instance);
            }

            return _member switch
            {
                PropertyInfo property => property.GetValue(instance),
                _ => ((FieldInfo)_member).GetValue(instance),
            };
        }

        private static object? InvokeCompiled(Func<object, object?> getter, object instance)
        {
            try
            {
                return getter(instance);
            }
            catch (TargetInvocationException ex)
            {
                // Match PropertyInfo.GetValue's one-layer wrapper so TryReadMember unwraps back to the getter's own exception.
                throw new TargetInvocationException(ex);
            }
        }

        public override bool TryCompareSameType(
            object actual,
            object expected,
            bool boxOnMismatch,
            out bool areEqual,
            out object? actualValue,
            out object? expectedValue,
            out Exception? actualException,
            out Exception? expectedException)
        {
            if (_canTryFastCompare)
            {
                var comparer = _typedComparer;
                if (comparer is null && !_comparerCompiled && ++_accessCount >= 2)
                {
                    _comparerCompiled = true;
                    comparer = _typedComparer = TryCompileTypedComparer(_member, _declaredType);
                }

                if (comparer is not null)
                {
                    return comparer.TryCompare(
                        actual,
                        expected,
                        boxOnMismatch,
                        out areEqual,
                        out actualValue,
                        out expectedValue,
                        out actualException,
                        out expectedException);
                }
            }

            areEqual = false;
            actualValue = null;
            expectedValue = null;
            actualException = null;
            expectedException = null;
            return false;
        }

        private static bool IsDirectLeafType(Type type) =>
            type == typeof(int)
            || type == typeof(string)
            || type == typeof(bool)
            || type == typeof(long)
            || type == typeof(double)
            || type == typeof(float)
            || type == typeof(decimal)
            || type == typeof(byte)
            || type == typeof(sbyte)
            || type == typeof(short)
            || type == typeof(ushort)
            || type == typeof(uint)
            || type == typeof(ulong)
            || type == typeof(nint)
            || type == typeof(nuint)
            || type == typeof(char)
            || type == typeof(Guid)
            || type == typeof(DateTime)
            || type == typeof(DateTimeOffset)
            || type == typeof(TimeSpan)
#if NET8_0_OR_GREATER
            || type == typeof(DateOnly)
            || type == typeof(TimeOnly)
            || type == typeof(Int128)
            || type == typeof(UInt128)
#endif
            || type.IsEnum;

        private static Func<object, object?>? TryCompileGetter(MemberInfo member)
        {
            if (member.DeclaringType is not { } declaringType)
                return null;

            if (member is PropertyInfo property && property.GetGetMethod(nonPublic: false) is null)
                return null;

            try
            {
                var param = Expression.Parameter(typeof(object), "instance");
                var typed = declaringType.IsValueType
                    ? Expression.Unbox(param, declaringType)
                    : Expression.Convert(param, declaringType);
                Expression access = member is PropertyInfo prop
                    ? Expression.Property(typed, prop)
                    : Expression.Field(typed, (FieldInfo)member);
                var body = access.Type.IsValueType ? Expression.Convert(access, typeof(object)) : access;
                return Expression.Lambda<Func<object, object?>>(body, param).Compile();
            }
            catch
            {
                return null;
            }
        }

        [UnconditionalSuppressMessage("AOT", "IL3050",
            Justification = "ReflectionShapeProvider is only used when reflection is enabled; trimmed/AOT apps use RegisteredShapeProvider.")]
        private static ITypedMemberComparer? TryCompileTypedComparer(MemberInfo member, Type memberType)
        {
            if (member.DeclaringType is not { } declaringType)
                return null;

            if (member is PropertyInfo property && property.GetGetMethod(nonPublic: false) is null)
                return null;

            try
            {
                var param = Expression.Parameter(typeof(object), "instance");
                var typed = declaringType.IsValueType
                    ? Expression.Unbox(param, declaringType)
                    : Expression.Convert(param, declaringType);
                Expression access = member is PropertyInfo prop
                    ? Expression.Property(typed, prop)
                    : Expression.Field(typed, (FieldInfo)member);
                var delegateType = typeof(Func<,>).MakeGenericType(typeof(object), memberType);
                var getter = Expression.Lambda(delegateType, access, param).Compile();
                var honoursFloatTolerance = Internals.Numbers.HonoursDefaultTolerance(memberType);
                var comparerType = typeof(TypedMemberComparer<>).MakeGenericType(memberType);
                return (ITypedMemberComparer)Activator.CreateInstance(comparerType, getter, honoursFloatTolerance)!;
            }
            catch
            {
                return null;
            }
        }

        private interface ITypedMemberComparer
        {
            bool TryCompare(
                object actual,
                object expected,
                bool boxOnMismatch,
                out bool areEqual,
                out object? actualValue,
                out object? expectedValue,
                out Exception? actualException,
                out Exception? expectedException);
        }

        private sealed class TypedMemberComparer<TMember>(Func<object, TMember> getter, bool honoursFloatTolerance) : ITypedMemberComparer
        {
            public bool TryCompare(
                object actual,
                object expected,
                bool boxOnMismatch,
                out bool areEqual,
                out object? actualValue,
                out object? expectedValue,
                out Exception? actualException,
                out Exception? expectedException)
            {
                if (honoursFloatTolerance && ShouldlyConfiguration.DefaultFloatingPointTolerance > 0.0d)
                {
                    areEqual = false;
                    actualValue = null;
                    expectedValue = null;
                    actualException = null;
                    expectedException = null;
                    return false;
                }

                TMember actualVal = default!;
                TMember expectedVal = default!;
                actualException = null;
                expectedException = null;

                var actualRead = true;
                try
                {
                    actualVal = getter(actual);
                }
                catch (Exception ex)
                {
                    actualException = ex;
                    actualRead = false;
                }

                var expectedRead = true;
                try
                {
                    expectedVal = getter(expected);
                }
                catch (Exception ex)
                {
                    expectedException = ex;
                    expectedRead = false;
                }

                if (!actualRead || !expectedRead)
                {
                    areEqual = false;
                    actualValue = boxOnMismatch && actualRead ? actualVal : null;
                    expectedValue = boxOnMismatch && expectedRead ? expectedVal : null;
                    return true;
                }

                if (EqualityComparer<TMember>.Default.Equals(actualVal, expectedVal))
                {
                    areEqual = true;
                    actualValue = null;
                    expectedValue = null;
                    return true;
                }

                areEqual = false;
                actualValue = boxOnMismatch ? actualVal : null;
                expectedValue = boxOnMismatch ? expectedVal : null;
                return true;
            }
        }
    }
}
