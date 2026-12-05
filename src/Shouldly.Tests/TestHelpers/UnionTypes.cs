namespace Shouldly.Tests.TestHelpers;

// C# 15 union types, for the scenarios that check Shouldly reads a union as what it holds. On .NET Framework the
// Polyfill package declares UnionAttribute and IUnion, and Shouldly's netstandard2.0 build recognises them by name.

public record class Cat(string Name);

public record class Dog(string Name);

public union Pet(Cat, Dog);

// A union with a value-type case.
public union IdOrName(int, string);

// A union with an equality rule of its own, registered in ModuleInitializer: labels are equal ignoring case.
public union Label(string, int);

/// <summary>
/// A hand-written union that follows the union pattern without implementing IUnion, so Shouldly recognises it by its
/// attribute and its Value property, on every runtime. As a class with no Equals of its own, it compares by reference.
/// </summary>
[System.Runtime.CompilerServices.Union]
public sealed class Outcome
{
    public Outcome(int? value) => Value = value;

    public Outcome(string? value) => Value = value;

    public object? Value { get; }
}

/// <summary>
/// Has a Value property, but isn't marked as a union, so it is read as itself.
/// </summary>
public readonly struct Boxed(object? value)
{
    public object? Value { get; } = value;
}
