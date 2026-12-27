namespace Shouldly.Equivalency.SourceGeneration.Model;

/// <summary>How generated code refers to a type.</summary>
internal abstract record TypeReference
{
    private TypeReference()
    {
    }

    /// <summary>A type that C# can write, so that a value can be cast to it.</summary>
    public abstract record Writable : TypeReference;

    /// <param name="Name">The name in C#, from <c>global::</c> on.</param>
    public sealed record Named(string Name) : Writable;

    /// <summary>A type that is, or holds, an anonymous type. It has no name, and is written as an example of its value.</summary>
    public sealed record ByExample(TypeExample Example) : Writable;

    /// <summary>
    /// A type that is private, or that generated code can't name for another reason. It is looked up by name: with a
    /// constant name, trimming keeps it.
    /// </summary>
    /// <param name="MetadataName">The name as <see cref="Type.GetType(string)"/> takes it.</param>
    public sealed record LookedUp(string MetadataName) : TypeReference;
}

/// <summary>An expression that is never evaluated, for the compiler to infer a type from.</summary>
internal abstract record TypeExample
{
    private TypeExample()
    {
    }

    /// <param name="Type">The type's name in C#.</param>
    public sealed record DefaultOf(string Type) : TypeExample;

    public sealed record AnonymousObject(EquatableArray<ExampleProperty> Properties) : TypeExample;

    public sealed record ArrayOf(TypeExample Element, int Rank) : TypeExample;

    /// <param name="Definition">The name in C# of the generic type, without its type arguments.</param>
    public sealed record GenericOf(string Definition, EquatableArray<ExampleArgument> Arguments) : TypeExample;
}

internal sealed record ExampleProperty(string Name, TypeExample Value);

/// <param name="MustBeAClass">Whether the type parameter has the <c>class</c> constraint.</param>
internal sealed record ExampleArgument(TypeExample Value, bool MustBeAClass = false);
