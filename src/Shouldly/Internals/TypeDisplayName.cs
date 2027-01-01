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

    /// <summary>
    /// A generic type's open generic definition as C# <c>typeof(...)</c> spells it, e.g. <c>Result&lt;,&gt;</c>,
    /// <c>Container.Result&lt;,&gt;</c>, or <c>Outer&lt;&gt;.Inner&lt;,&gt;</c>.
    /// </summary>
    public static string OpenGeneric(Type type)
    {
        if (type.DeclaringType is null)
            return FormatOpenSegment(type.Name);

        var parts = new Stack<string>();
        for (var current = type; current is not null; current = current.DeclaringType)
            parts.Push(FormatOpenSegment(current.Name));

        return string.Join(".", parts);
    }

    /// <summary>
    /// A type as C# code outside any namespace names it, e.g. <c>Outer&lt;System.Int32&gt;.Inner[]</c>.
    /// </summary>
    public static string CSharp(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying)
            return CSharp(underlying) + "?";

        // C# writes the ranks of an array of arrays from the outside in.
        var ranks = "";
        for (; type.IsArray; type = type.GetElementType()!)
            ranks += $"[{new string(',', type.GetArrayRank() - 1)}]";
        if (ranks.Length > 0)
            return CSharp(type) + ranks;

        // A nested type's arguments start with those of the types it is in.
        var arguments = type.GetGenericArguments();
        var name = "";
        for (var current = type; current is not null; current = current.DeclaringType)
        {
            var inherited = current.DeclaringType?.GetGenericArguments().Length ?? 0;
            var own = arguments.Take(current.GetGenericArguments().Length).Skip(inherited).Select(CSharp).ToList();
            var segment = Identifier(WithoutFile(WithoutArity(current.Name))) + (own.Count > 0 ? $"<{string.Join(", ", own)}>" : "");
            name = name.Length > 0 ? $"{segment}.{name}" : segment;
        }

        return string.IsNullOrEmpty(type.Namespace) ? name : $"{string.Join(".", type.Namespace!.Split('.').Select(Identifier))}.{name}";
    }

    public static bool IsFileLocal(Type type) =>
        WithoutFile(type.Name) != type.Name;

    // The compiler names a type that is local to its file <File>F, a hash of 64 digits, two underscores and the type's name.
    private static string WithoutFile(string name)
    {
        var hash = name.IndexOf(">F", StringComparison.Ordinal) + 2;
        return name.StartsWith("<", StringComparison.Ordinal) && hash >= 2 && name.IndexOf("__", hash, StringComparison.Ordinal) == hash + 64
            ? name[(hash + 66)..]
            : name;
    }

    private static string Identifier(string name) =>
        Keywords.Contains(name) ? "@" + name : name;

    private static readonly HashSet<string> Keywords =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue",
        "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally",
        "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
        "long", "namespace", "new", "null", "object", "operator", "out", "override", "params", "private", "protected",
        "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string",
        "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
        "using", "virtual", "void", "volatile", "while"
    ];

    private static string FormatOpenSegment(string name)
    {
        var tick = name.IndexOf('`');
        return tick >= 0 && int.TryParse(name[(tick + 1)..], out var arity) && arity > 0
            ? $"{name[..tick]}<{new string(',', arity - 1)}>"
            : name;
    }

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
