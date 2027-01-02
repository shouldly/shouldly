using System.Collections.Concurrent;

namespace Shouldly.Internals;

/// <summary>
/// Reads a C# 15 union as what it holds, as C#'s patterns do.
/// </summary>
/// <remarks>
/// Before .NET 11 each project declares its own <c>UnionAttribute</c> and <c>IUnion</c>, and a hand-written union
/// needn't implement <c>IUnion</c>, so those are found by the attribute's name. Trimming removes their <c>Value</c>
/// unless generated code has registered it.
/// </remarks>
static class Unions
{
    private const string UnionAttributeName = "System.Runtime.CompilerServices.UnionAttribute";
    private const string IUnionName = "System.Runtime.CompilerServices.IUnion";
    private const string MemberProviderName = "IUnionMembers";

    // Far deeper than unions nest, but a union that is a class can hold itself.
    public const int MaxDepth = 32;

    // Null for a type that isn't a union.
    private static readonly ConcurrentDictionary<Type, Func<object, object?>?> Readers = new();

    public static void Register(Type type, Func<object, object?> read) =>
        Readers[type] = read;

    /// <summary>
    /// Whether <paramref name="value"/> is a union, and what it holds: null for an empty one.
    /// </summary>
    public static bool TryGetContents([NotNullWhen(true)] object? value, out object? contents)
    {
        // A union can be a sequence too.
        if (value is ICapturedSequence captured)
            value = captured.Original;

#if NET11_0_OR_GREATER
        if (value is IUnion union)
        {
            contents = union.Value;
            return true;
        }
#endif

        if (value is null or string or int or bool or long or double or float or decimal or byte or char or Guid or DateTime)
        {
            contents = null;
            return false;
        }

        if (Readers.GetOrAdd(value.GetType(), FindReader) is { } read)
        {
            contents = read(value);
            return true;
        }

        contents = null;
        return false;
    }

    public static bool IsUnion([NotNullWhen(true)] object? value) =>
        TryGetContents(value, out _);

    public static bool IsUnionType(Type type) =>
#if NET11_0_OR_GREATER
        typeof(IUnion).IsAssignableFrom(type) ||
#endif
        type.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == UnionAttributeName);

    /// <summary>What <paramref name="value"/> holds when it is a union; otherwise <paramref name="value"/> itself.</summary>
    public static object? Unwrap(object? value) =>
        TryGetContents(value, out var contents) ? contents : value;

    /// <summary>
    /// The sequences two values are compared as when either is a union, or false when what they hold isn't compared
    /// item by item.
    /// </summary>
    public static bool TryGetHeldSequences(
        object actual,
        object expected,
        [NotNullWhen(true)] out object? heldActual,
        [NotNullWhen(true)] out object? heldExpected)
    {
        heldActual = actual;
        heldExpected = expected;
        for (var depth = 0; IsUnion(heldActual) || IsUnion(heldExpected); depth++)
        {
            if (depth == MaxDepth)
                return false;

            heldActual = Unwrap(heldActual);
            heldExpected = Unwrap(heldExpected);
        }

        return heldActual is not null && heldExpected is not null &&
               !XmlValues.IsXml(heldActual) &&
               EqualityStep.CanBeWalkedAgainst(heldActual, heldExpected) &&
               EqualityStep.CanBeWalkedAgainst(heldExpected, heldActual) &&
               EqualityStep.HaveSameArrayShape(heldExpected, heldActual);
    }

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

    // Keep in step with the generator's TypeTraits.FindValueOfUnion.
    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Finds the Value property of a union. If trimming removed it, FindReader throws, and says how to keep it.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "Finds the Value property of an interface that a union implements. If trimming removed it, FindReader throws, and says how to keep it.")]
    private static PropertyInfo? FindValueProperty(Type type)
    {
        // C# reads a nested IUnionMembers in place of the union's own members.
        var interfaces = type.GetInterfaces();
        return ValueOf(interfaces.FirstOrDefault(candidate => candidate.Name == MemberProviderName && IsNestedIn(candidate, type))) ??
               type.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance, null, typeof(object), Type.EmptyTypes, null) ??
               ValueOf(interfaces.FirstOrDefault(candidate => candidate.FullName == IUnionName));

        // GetProperty doesn't search the interfaces that an interface inherits.
        static PropertyInfo? ValueOf(Type? provider) =>
            provider?.GetInterfaces().Prepend(provider)
                .Select(source => source.GetProperty("Value"))
                .FirstOrDefault(property => property?.PropertyType == typeof(object));
    }

    private static bool IsNestedIn(Type nested, Type type) =>
        nested.DeclaringType == (type.IsGenericType ? type.GetGenericTypeDefinition() : type);
}
