namespace Shouldly.Equivalency;

/// <summary>
/// The type a value is compared as: its own, unless it is a proxy, which is compared as the class it stands in for (#1540).
/// </summary>
internal static class ProxiedType
{
    /// <summary>
    /// A proxy is a class made at run time that derives from a compiled one, such as those EF Core makes to load an
    /// entity's data lazily. What it adds is how it works (EF Core's have a public <c>LazyLoader</c>, with nothing in it
    /// to compare) and none of the data. Nor can a proxy have a generated shape, whereas the class it stands in for can.
    /// </summary>
    /// <remarks>
    /// Only a class that could have been created itself is stood in for. Libraries also make types at run time to hold
    /// data of their own, and derive them from an abstract class (Dynamic LINQ's <c>DynamicClass</c>) or from
    /// <see cref="object"/>. Those are compared as what they are, or their data would be left out.
    /// </remarks>
    public static Type Of(Type type)
    {
        if (type.IsValueType)
            return type;

        var compiled = type;
        while (compiled.Assembly.IsDynamic)
        {
            if (compiled.BaseType is not { } baseType)
                return type;

            compiled = baseType;
        }

        return compiled.IsAbstract || compiled == typeof(object) ? type : compiled;
    }
}
