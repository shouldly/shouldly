using System.Text;
using Microsoft.CodeAnalysis;
using Shouldly.Equivalency.SourceGeneration.Model;

namespace Shouldly.Equivalency.SourceGeneration.Reading;

/// <summary>The ways generated code can refer to a type.</summary>
internal sealed class TypeNames(Compilation compilation)
{
    // The assemblies that are only referenced with an extern alias. A name that starts with global:: doesn't reach them,
    // or reaches the type of the same name in another version of the assembly.
    private readonly HashSet<ISymbol> _behindAlias = new(
        compilation.References
            .Where(reference => !reference.Properties.Aliases.IsDefaultOrEmpty && !reference.Properties.Aliases.Contains(MetadataReferenceProperties.GlobalAlias))
            .Select(compilation.GetAssemblyOrModuleSymbol)
            .OfType<ISymbol>(),
        SymbolEqualityComparer.Default);

    /// <summary>
    /// Whether generated code can write the type's name. It can't for a private or file-local type, one marked
    /// <c>[Obsolete]</c> as an error, or one of an assembly behind an extern alias.
    /// </summary>
    public bool IsNameable(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => IsNameable(array.ElementType),
        IDynamicTypeSymbol => true,
        INamedTypeSymbol named =>
            !named.IsAnonymousType &&
            IsDefinitionNameable(named) &&
            (named.ContainingType is null || IsNameable(named.ContainingType)) &&
            named.TypeArguments.All(IsNameable),
        _ => false
    };

    public static bool IsObsoleteAsError(ISymbol symbol) =>
        symbol.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.MetadataFullName() == "System.ObsoleteAttribute" &&
            attribute.ConstructorArguments is [_, { Value: true }]);

    public static bool ContainsAnonymousType(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => ContainsAnonymousType(array.ElementType),
        INamedTypeSymbol named =>
            named.IsAnonymousType ||
            named.TypeArguments.Any(ContainsAnonymousType) ||
            named.ContainingType is not null && ContainsAnonymousType(named.ContainingType),
        _ => false
    };

    /// <summary>The type's name in C#.</summary>
    public static string InCSharp(ITypeSymbol type)
    {
        switch (type)
        {
            case IDynamicTypeSymbol:
                return "object";

            case ITypeParameterSymbol:
                return type.Name;

            case IArrayTypeSymbol:
                var ranks = "";
                var element = type;
                while (element is IArrayTypeSymbol array)
                {
                    ranks += "[" + new string(',', array.Rank - 1) + "]";
                    element = array.ElementType;
                }

                return InCSharp(element) + ranks;

            default:
                var named = (INamedTypeSymbol)type;
                var prefix = named.ContainingType is { } containing
                    ? InCSharp(containing)
                    : "global::" + string.Join(".", NamespacesOf(named).Select(CSharpText.Identifier));
                var separator = prefix.EndsWith(":", StringComparison.Ordinal) ? "" : ".";
                var arguments = named.TypeArguments.Length == 0 ? "" : "<" + string.Join(", ", named.TypeArguments.Select(InCSharp)) + ">";
                return prefix + separator + CSharpText.Identifier(named.Name) + arguments;
        }
    }

    /// <summary>
    /// The type's name as <see cref="Type.GetType(string)"/> takes it. An anonymous type, which has no name yet, is
    /// written as its properties, so that this also tells any two types apart.
    /// </summary>
    public static string InMetadata(ITypeSymbol type, bool withAssembly = true)
    {
        switch (type)
        {
            case IDynamicTypeSymbol:
                return "System.Object";

            case ITypeParameterSymbol:
                return "!" + type.Name;

            case IPointerTypeSymbol pointer:
                return InMetadata(pointer.PointedAtType, withAssembly: false) + "*";

            case IFunctionPointerTypeSymbol:
                return type.ToDisplayString();

            case IArrayTypeSymbol array:
                var name = InMetadata(array.ElementType, withAssembly: false) + "[" + new string(',', array.Rank - 1) + "]";
                return withAssembly ? name + AssemblyOf(ElementOf(array)) : name;

            case INamedTypeSymbol { IsAnonymousType: true }:
                return "{" + string.Join(";", type.GetMembers().OfType<IPropertySymbol>().Select(property => property.Name + ":" + InMetadata(property.Type))) + "}";

            default:
                var named = (INamedTypeSymbol)type;
                var written = new StringBuilder(EscapedFullName(named));
                var arguments = AllArgumentsOf(named).ToList();
                if (arguments.Count > 0)
                    written.Append('[').Append(string.Join(",", arguments.Select(argument => "[" + InMetadata(argument) + "]"))).Append(']');
                if (withAssembly)
                    written.Append(AssemblyOf(named));
                return written.ToString();
        }
    }

    /// <summary>
    /// How to refer to a type. Null for one that can't be written or looked up: private, and holding an anonymous type.
    /// </summary>
    public TypeReference? Reference(ITypeSymbol type)
    {
        if (Writable(type) is { } writable)
            return writable;

        return ContainsAnonymousType(type) || type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer
            ? null
            : new TypeReference.LookedUp(InMetadata(type));
    }

    /// <summary>How to write a type in C#, or null when it can't be.</summary>
    public TypeReference.Writable? Writable(ITypeSymbol type)
    {
        if (IsNameable(type))
            return new TypeReference.Named(InCSharp(type));

        return ContainsAnonymousType(type) && Example(type) is { } example ? new TypeReference.ByExample(example) : null;
    }

    private TypeExample? Example(ITypeSymbol type)
    {
        if (IsNameable(type))
            return new TypeExample.DefaultOf(InCSharp(type));

        switch (type)
        {
            case INamedTypeSymbol { IsAnonymousType: true }:
                var properties = new List<ExampleProperty>();
                foreach (var property in type.GetMembers().OfType<IPropertySymbol>())
                {
                    if (Example(property.Type) is not { } value)
                        return null;
                    properties.Add(new(property.Name, value));
                }

                return new TypeExample.AnonymousObject(properties.ToEquatableArray());

            case IArrayTypeSymbol array:
                return Example(array.ElementType) is { } element ? new TypeExample.ArrayOf(element, array.Rank) : null;

            case INamedTypeSymbol { ContainingType: null } named when ContainsAnonymousType(named) && IsDefinitionNameable(named) && HasNoConstraintsToRepeat(named):
                var arguments = new List<ExampleArgument>();
                for (var i = 0; i < named.TypeArguments.Length; i++)
                {
                    if (Example(named.TypeArguments[i]) is not { } argument)
                        return null;
                    arguments.Add(new(argument, named.OriginalDefinition.TypeParameters[i].HasReferenceTypeConstraint));
                }

                var definition = InCSharp(named.OriginalDefinition);
                return new TypeExample.GenericOf(definition.Substring(0, definition.IndexOf('<')), arguments.ToEquatableArray());

            default:
                return null;
        }
    }

    private bool IsDefinitionNameable(INamedTypeSymbol type) =>
        !type.IsFileLocal &&
        !IsObsoleteAsError(type) &&
        !_behindAlias.Contains(type.ContainingAssembly) &&
        compilation.IsSymbolAccessibleWithin(type.OriginalDefinition, compilation.Assembly);

    /// <summary>Whether a generic function without the type's constraints can return it.</summary>
    private static bool HasNoConstraintsToRepeat(INamedTypeSymbol type) =>
        type.OriginalDefinition.TypeParameters.All(parameter =>
            parameter is { ConstraintTypes.Length: 0, HasValueTypeConstraint: false, HasConstructorConstraint: false, HasUnmanagedTypeConstraint: false });

    private static IEnumerable<string> NamespacesOf(INamedTypeSymbol type)
    {
        var names = new Stack<string>();
        for (var current = type.ContainingNamespace; current is { IsGlobalNamespace: false }; current = current.ContainingNamespace)
            names.Push(current.Name);
        return names;
    }

    private static IEnumerable<ITypeSymbol> AllArgumentsOf(INamedTypeSymbol type) =>
        (type.ContainingType is { } containing ? AllArgumentsOf(containing) : []).Concat(type.TypeArguments);

    private static ITypeSymbol ElementOf(ITypeSymbol type) =>
        type is IArrayTypeSymbol array ? ElementOf(array.ElementType) : type;

    private static string AssemblyOf(ITypeSymbol type) =>
        type.ContainingAssembly is { } assembly ? ", " + assembly.Name : "";

    private static string EscapedFullName(INamedTypeSymbol type)
    {
        if (type.ContainingType is { } containing)
            return EscapedFullName(containing) + "+" + Escape(type.MetadataName);

        return string.Concat(NamespacesOf(type).Select(name => Escape(name) + ".")) + Escape(type.MetadataName);

        static string Escape(string name) =>
            string.Concat(name.Select(c => c is '\\' or '+' or ',' or '[' or ']' or '&' or '*' ? "\\" + c : c.ToString()));
    }
}
