namespace Shouldly.Internals;

/// <summary>
/// Formats a <see cref="Type"/> as a stable, readable name without assembly-qualified generic arguments
/// (which would leak runtime versions into failure messages) or compiler-generated anonymous type names.
/// </summary>
internal static class TypeDisplayName
{
    /// <summary>
    /// A type's namespace- and outer-type-qualified name, e.g. <c>System.Collections.Generic.List&lt;System.Int32&gt;</c>.
    /// </summary>
    public static string Full(Type type) => Format(type, qualified: true);

    /// <summary>
    /// A type's unqualified name as source code would spell it, e.g. <c>List&lt;Int32&gt;</c>.
    /// </summary>
    public static string Short(Type type) => Format(type, qualified: false);

    private static string Format(Type type, bool qualified)
    {
        if (type.IsArray)
            return $"{Format(type.GetElementType()!, qualified)}[{new string(',', type.GetArrayRank() - 1)}]";

        if (Nullable.GetUnderlyingType(type) is { } underlying)
            return $"{Format(underlying, qualified)}?";

        if (type.IsGenericParameter)
            return type.Name;

        if (TypeInspection.IsAnonymous(type))
            return "<anonymous type>";

        var name = WithoutArity(type.Name);
        if (qualified)
        {
            for (var outer = type.DeclaringType; outer is not null; outer = outer.DeclaringType)
                name = $"{WithoutArity(outer.Name)}+{name}";

            if (!string.IsNullOrEmpty(type.Namespace))
                name = $"{type.Namespace}.{name}";
        }

        return type.IsGenericType
            ? $"{name}<{string.Join(", ", type.GetGenericArguments().Select(argument => Format(argument, qualified)))}>"
            : name;
    }

    private static string WithoutArity(string name) =>
        name.IndexOf('`') is var tick and >= 0 ? name[..tick] : name;
}
