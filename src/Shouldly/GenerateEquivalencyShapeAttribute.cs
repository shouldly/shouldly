namespace Shouldly;

/// <summary>
/// Asks the Shouldly.SourceGeneration package for the shape of a type, so that
/// <c>ShouldBeEquivalentTo</c> can compare its values without reflection. Without that package it does nothing.
/// </summary>
/// <remarks>
/// The types a <c>ShouldBeEquivalentTo</c> call mentions, and the types of their members, need no attribute. A type
/// needs one when nothing says ahead of time that a value of it will turn up: a <c>Circle</c> held as a <c>Shape</c>,
/// or a value passed through a helper as an <c>object</c>. Put it on the type, or name the type on the assembly:
/// <code>[assembly: GenerateEquivalencyShape(typeof(Circle))]</code>
/// <para>
/// A C# 15 union that doesn't implement .NET 11's own <c>IUnion</c> needs one in a trimmed or NativeAOT app, for any
/// assertion to read what it holds, unless a <c>ShouldBeEquivalentTo</c> call mentions it.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true, Inherited = false)]
public sealed class GenerateEquivalencyShapeAttribute : Attribute
{
    /// <summary>Asks for the shape of the type the attribute is on.</summary>
    public GenerateEquivalencyShapeAttribute()
    {
    }

    /// <summary>Asks for the shape of <paramref name="type"/>.</summary>
    public GenerateEquivalencyShapeAttribute(Type type) =>
        Type = type;

    /// <summary>The type to generate a shape for, or null for the type the attribute is on.</summary>
    public Type? Type { get; }
}
