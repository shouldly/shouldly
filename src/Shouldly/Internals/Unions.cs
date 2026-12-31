using System.Collections.Concurrent;

namespace Shouldly.Internals;

/// <summary>
/// C# 15 union types. A union holds one value of one of its case types, and C# reads a union as what it holds: a type
/// pattern such as <c>pet is Dog</c> tests what the union holds, and the <c>null</c> pattern matches a union that holds
/// nothing. Shouldly reads a union the same way, so it compares, formats and checks the type of what a union holds,
/// and takes an empty union for null (see <see cref="NullEquivalence"/>).
/// </summary>
/// <remarks>
/// <para>
/// A union is a class or struct marked <c>[System.Runtime.CompilerServices.Union]</c> whose <c>Value</c> property
/// returns what it holds. The compiler generates one for a <c>union</c> declaration, and implements <c>IUnion</c>.
/// From .NET 11 that interface is .NET's own, and the net11.0 build reads a union through it, which needs no
/// reflection.
/// </para>
/// <para>
/// Any other union is recognised by the name of its attribute, and read by reflection: a hand-written one needn't
/// implement <c>IUnion</c>, and a project for an older .NET declares the attribute and the interface itself, so they
/// are different types in each assembly. Trimming keeps the attribute but not <c>Value</c>, which nothing is seen to
/// use. The code that Shouldly.SourceGeneration generates registers how to read such a union; without that, reading
/// it throws, rather than comparing the union as something else.
/// </para>
/// </remarks>
static class Unions
{
    private const string UnionAttributeName = "System.Runtime.CompilerServices.UnionAttribute";
    private const string IUnionName = "System.Runtime.CompilerServices.IUnion";
    private const string MemberProviderName = "IUnionMembers";

    // How to read what a union of each type met holds, or null for a type that isn't a union.
    private static readonly ConcurrentDictionary<Type, Func<object, object?>?> Readers = new();

    /// <summary>Says how to read what a union of a type holds, so that it takes no reflection.</summary>
    public static void Register(Type type, Func<object, object?> read) =>
        Readers[type] = read;

    /// <summary>
    /// Whether <paramref name="value"/> is a union. When it is, <paramref name="contents"/> is what it holds: null
    /// for an empty union.
    /// </summary>
    public static bool TryGetContents([NotNullWhen(true)] object? value, out object? contents)
    {
        // A union can be a sequence too, which an assertion or its message may have captured.
        if (value is ICapturedSequence captured)
            value = captured.Original;

#if NET11_0_OR_GREATER
        if (value is IUnion union)
        {
            contents = union.Value;
            return true;
        }
#endif

        if (value is not null && Readers.GetOrAdd(value.GetType(), FindReader) is { } read)
        {
            contents = read(value);
            return true;
        }

        contents = null;
        return false;
    }

    /// <summary>Whether <paramref name="value"/> is a union.</summary>
    public static bool IsUnion([NotNullWhen(true)] object? value) =>
        TryGetContents(value, out _);

    /// <summary>Whether a value of <paramref name="type"/> is a union.</summary>
    public static bool IsUnionType(Type type) =>
#if NET11_0_OR_GREATER
        typeof(IUnion).IsAssignableFrom(type) ||
#endif
        type.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == UnionAttributeName);

    /// <summary>Whether <paramref name="value"/> is a union that holds nothing.</summary>
    public static bool IsEmpty([NotNullWhen(true)] object? value) =>
        TryGetContents(value, out var contents) && contents is null;

    /// <summary>What <paramref name="value"/> holds when it is a union; otherwise <paramref name="value"/> itself.</summary>
    public static object? Unwrap(object? value) =>
        TryGetContents(value, out var contents) ? contents : value;

    private static Func<object, object?>? FindReader(Type type)
    {
        if (!IsUnionType(type))
            return null;

        return FindValueProperty(type) is { } property
            ? property.GetValue
            : throw new NotSupportedException(
                $"{TypeDisplayName.Full(type)} is marked as a union, but Shouldly can't find the Value property that says what it holds. " +
                "Trimming or NativeAOT has most likely removed it. Reference the Shouldly.SourceGeneration package, and put " +
                "[GenerateEquivalencyShape] on the type or [assembly: GenerateEquivalencyShape(typeof(...))] in the test project.");
    }

    // The generator's TypeTraits.FindValueOfUnion finds the same property of a symbol.
    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Finds the Value property of a union. If trimming removed it, FindReader throws, and says how to keep it.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "Finds the Value property of an interface that a union implements. If trimming removed it, FindReader throws, and says how to keep it.")]
    private static PropertyInfo? FindValueProperty(Type type)
    {
        // A union can nest an interface that stands in for its own members, which C# then doesn't look at.
        var interfaces = type.GetInterfaces();
        return ValueOf(interfaces.FirstOrDefault(candidate => candidate.Name == MemberProviderName && IsNestedIn(candidate, type))) ??
               type.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance, null, typeof(object), Type.EmptyTypes, null) ??
               ValueOf(interfaces.FirstOrDefault(candidate => candidate.FullName == IUnionName));

        // An interface's own GetProperty doesn't look at the interfaces it inherits from.
        static PropertyInfo? ValueOf(Type? provider) =>
            provider?.GetInterfaces().Prepend(provider)
                .Select(source => source.GetProperty("Value"))
                .FirstOrDefault(property => property?.PropertyType == typeof(object));
    }

    // The type an interface is nested in is the generic definition, whatever its type arguments.
    private static bool IsNestedIn(Type nested, Type type) =>
        nested.DeclaringType == (type.IsGenericType ? type.GetGenericTypeDefinition() : type);
}
