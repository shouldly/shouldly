namespace Shouldly.Equivalency;

/// <summary>
/// What the shape providers know of .NET's own types without reflecting over their members, so that the reflection
/// provider and the generated shapes agree on it.
/// </summary>
internal static class FrameworkTypes
{
    /// <summary>A type compared as a single value, whichever provider is asked.</summary>
    public static bool IsBuiltInLeaf(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        if (type.IsPrimitive || type.IsEnum || type == typeof(string))
            return true;

#if NET8_0_OR_GREATER
        // JSON is compared as JSON, whole. Its members say little of it: a JsonElement's only its kind.
        if (Internals.JsonValues.IsJsonType(type))
            return true;
#endif

        // User-defined delegate types live in the user's assembly (not System.*), so ShipsWithDotNet doesn't cover them.
        // Walking Target and Method is never what the user wants.
        if (typeof(Delegate).IsAssignableFrom(type))
            return true;

        // Nor does it cover a user's own reflection type, such as one derived from TypeDelegator. Some of the members it
        // inherits throw (Type.GenericParameterPosition, unless it is a type parameter), so it can't be walked.
        return typeof(MemberInfo).IsAssignableFrom(type);
    }

    /// <summary>
    /// Framework types whose primary state is held behind indexers or methods rather than public properties, so
    /// member-wise comparison would compare only metadata (Capacity, Length, Options, Headers, IsClosed) and silently pass
    /// on differing contents, or throw on unsupported properties (such as Stream timeouts).
    /// </summary>
    public static bool IsOpaque(Type type)
    {
        if (typeof(StringBuilder).IsAssignableFrom(type)
            || typeof(Regex).IsAssignableFrom(type)
            || typeof(TextWriter).IsAssignableFrom(type)
            || typeof(TextReader).IsAssignableFrom(type)
            || typeof(Stream).IsAssignableFrom(type)
            || typeof(SafeHandle).IsAssignableFrom(type)
            || typeof(CriticalHandle).IsAssignableFrom(type))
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
    /// A type derived from one of .NET's collection classes, which holds its items, so that any member the type adds is
    /// state of its own.
    /// </summary>
    public static bool DerivesFromFrameworkCollection(Type type)
    {
        for (var baseType = type.BaseType; baseType != null; baseType = baseType.BaseType)
        {
            if (ShipsWithDotNet(baseType) && typeof(IEnumerable).IsAssignableFrom(baseType))
                return true;
        }

        return false;
    }

    /// <summary>A type that ships with .NET itself, as opposed to one from the user or a third-party library.</summary>
    public static bool ShipsWithDotNet(Type type) =>
        type.Assembly.GetName().Name is { } name
        && (name is "mscorlib" or "netstandard" or "System" || name.StartsWith("System.", StringComparison.Ordinal));
}
