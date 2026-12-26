using System.Buffers;

namespace Shouldly.Internals;

/// <summary>
/// Shared type-trait checks used by both <see cref="Equivalency.ReflectionShapeProvider"/> and
/// <see cref="Failures.ExplanationWording"/> so resiliency, equivalency classification, and failure
/// explanations never disagree on whether a type is a record, an anonymous type, or defines its own equality.
/// </summary>
internal static class TypeInspection
{
    /// <summary>
    /// Whether <paramref name="type"/> is a record class or record struct with compiler-synthesized equality:
    /// its <c>Equals(T)</c>, the one <see cref="IEquatable{T}"/> of itself calls, is written by the compiler.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Looks for a record's compiler-generated Equals(T) on a type that has a live instance or is being shaped for equivalency. If trimming removed it, the type isn't taken for a record.")]
    public static bool IsRecord(Type type) =>
        type.GetMethod(nameof(Equals), BindingFlags.Public | BindingFlags.Instance, null, [type], null) is { } equals &&
        equals.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);

    /// <summary>
    /// Whether <paramref name="type"/> is a compiler-generated anonymous type.
    /// </summary>
    public static bool IsAnonymous(Type type) =>
        type.Name.Contains("AnonymousType") &&
        (type.Name.StartsWith("<>", StringComparison.Ordinal) || type.Name.StartsWith("VB$", StringComparison.Ordinal)) &&
        type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);

    /// <summary>
    /// Whether <paramref name="type"/> defines equality of its own, as <c>ShouldBe</c> reads it: it implements
    /// <see cref="IEquatable{T}"/> of itself or a base type, or it or a base type other than <see cref="object"/> or
    /// <see cref="ValueType"/> overrides <see cref="object.Equals(object)"/>. A struct's inherited
    /// field-by-field <c>Equals</c> doesn't count, and neither does the <c>Equals</c> of a type that <c>ShouldBe</c>
    /// compares by its contents instead: a tuple, whose <c>Equals</c> compares a collection-typed item by reference,
    /// and a <c>Memory&lt;T&gt;</c> / <c>ReadOnlyMemory&lt;T&gt;</c> / <c>ReadOnlySequence&lt;T&gt;</c>, whose
    /// <c>Equals</c> compares which buffer it wraps.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Equals(object) is virtual on System.Object, so it or its override is kept for any type that has a live instance or is being shaped for equivalency.")]
    public static bool DefinesEquality(Type type)
    {
        if (IsExcludedFromOwnEquality(type))
            return false;

        var equals = type.GetMethod(nameof(Equals), BindingFlags.Public | BindingFlags.Instance, null, [typeof(object)], null);
        if (equals?.DeclaringType is { } declaringType && declaringType != typeof(object) && declaringType != typeof(ValueType))
            return true;

        return ImplementsForItself(type, typeof(IEquatable<>));
    }

    /// <summary>
    /// Same as <see cref="DefinesEquality(Type)"/>, reusing an already-resolved declaring type for
    /// <see cref="object.Equals(object)"/> (such as from <see cref="OverriddenEquals.DeclaringType"/>).
    /// </summary>
    public static bool DefinesEquality(Type type, Type equalsDeclaringType)
    {
        if (IsExcludedFromOwnEquality(type))
            return false;

        return (equalsDeclaringType != typeof(object) && equalsDeclaringType != typeof(ValueType)) ||
               ImplementsForItself(type, typeof(IEquatable<>));
    }

    /// <summary>
    /// Whether <paramref name="type"/> implements an open generic interface (such as <see cref="IEquatable{T}"/>
    /// or <see cref="IComparable{T}"/>) for a type argument that <paramref name="type"/> is itself assignable to.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the interfaces of a type that has a live instance or is being shaped for equivalency. If trimming removed an implementation, the comparison didn't use it either.")]
    public static bool ImplementsForItself(Type type, Type openInterface)
    {
        foreach (var candidate in type.GetInterfaces())
        {
            if (candidate.IsGenericType &&
                candidate.GetGenericTypeDefinition() == openInterface &&
                candidate.GetGenericArguments()[0].IsAssignableFrom(type))
                return true;
        }

        return false;
    }

    private static bool IsExcludedFromOwnEquality(Type type)
    {
        if (Tuples.ComparesItemByItem(type))
            return true;

        if (!type.IsGenericType)
            return false;

        var definition = type.GetGenericTypeDefinition();
        return definition == typeof(Memory<>) ||
               definition == typeof(ReadOnlyMemory<>) ||
               definition == typeof(ReadOnlySequence<>);
    }
}
