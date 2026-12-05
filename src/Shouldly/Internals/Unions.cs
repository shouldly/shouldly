using System.Collections.Concurrent;

namespace Shouldly.Internals;

/// <summary>
/// C# 15 union types. A union holds one value of one of its case types, and C# reads a union as what it holds: a type
/// pattern such as <c>pet is Dog</c> tests what the union holds, and the <c>null</c> pattern matches a union that holds
/// nothing. Shouldly reads a union the same way, so it compares, formats and checks the type of what a union holds,
/// and takes an empty union for null (see <see cref="NullEquivalence"/>).
/// </summary>
/// <remarks>
/// A union is a class or struct marked <c>[System.Runtime.CompilerServices.Union]</c> whose <c>Value</c> property
/// returns what it holds. The compiler generates one for a <c>union</c> declaration, and implements <c>IUnion</c>.
/// A hand-written union follows the same pattern, and may expose <c>Value</c> through a nested <c>IUnionMembers</c>
/// interface instead. A project that targets a runtime older than .NET 11 declares the attribute and the interface
/// itself, so on those runtimes they are recognised by name.
/// </remarks>
static class Unions
{
    private const string UnionAttributeName = "System.Runtime.CompilerServices.UnionAttribute";
    private const string IUnionName = "System.Runtime.CompilerServices.IUnion";

    // The Value property of each type met, or null for a type that isn't a union.
    private static readonly ConcurrentDictionary<Type, PropertyInfo?> ValueProperties = new();

    /// <summary>
    /// Whether <paramref name="value"/> is a union. When it is, <paramref name="contents"/> is what it holds: null
    /// for an empty union.
    /// </summary>
    public static bool TryGetContents([NotNullWhen(true)] object? value, out object? contents)
    {
#if NET11_0_OR_GREATER
        if (value is IUnion union)
        {
            contents = union.Value;
            return true;
        }
#endif

        if (value is not null && ValueProperties.GetOrAdd(value.GetType(), FindValueProperty) is { } property)
        {
            contents = property.GetValue(value);
            return true;
        }

        contents = null;
        return false;
    }

    /// <summary>Whether <paramref name="value"/> is a union.</summary>
    public static bool IsUnion([NotNullWhen(true)] object? value) =>
        TryGetContents(value, out _);

    /// <summary>Whether <paramref name="value"/> is a union that holds nothing.</summary>
    public static bool IsEmpty([NotNullWhen(true)] object? value) =>
        TryGetContents(value, out var contents) && contents is null;

    /// <summary>What <paramref name="value"/> holds when it is a union; otherwise <paramref name="value"/> itself.</summary>
    public static object? Unwrap(object? value) =>
        TryGetContents(value, out var contents) ? contents : value;

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the Value property of a type that has a live instance, the property the compiler binds a union's patterns to. If trimming removed it, the value isn't taken for a union and is compared as it is.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "Reads the Value property of an IUnionMembers interface that a live instance implements. If trimming removed it, the value isn't taken for a union and is compared as it is.")]
    private static PropertyInfo? FindValueProperty(Type type)
    {
        if (!type.CustomAttributes.Any(_ => _.AttributeType.FullName == UnionAttributeName))
            return null;

        // A public Value, or one implemented explicitly: for IUnion, as the IUnion check above reads it on .NET 11, or for
        // a member provider.
        return type.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance, null, typeof(object), Type.EmptyTypes, null) ??
               type.GetInterfaces()
                   .Where(_ => _.FullName == IUnionName || _.Name == "IUnionMembers")
                   .Select(_ => _.GetProperty("Value"))
                   .FirstOrDefault(_ => _?.PropertyType == typeof(object));
    }
}
