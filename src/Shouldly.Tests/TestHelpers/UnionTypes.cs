namespace Shouldly.Tests.TestHelpers;

// C# 15 union types, for the scenarios that check Shouldly reads a union as what it holds. Before .NET 11 the Polyfill
// package declares UnionAttribute and IUnion, and Shouldly's builds for those recognise them by name.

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

#if NET
/// <summary>
/// A hand-written union whose members are those of the interface it nests, which C# reads in place of its own. Its own
/// Value says something else.
/// </summary>
[System.Runtime.CompilerServices.Union]
public sealed class Reading<T>(object? held) : Reading<T>.IUnionMembers
{
    public object? Value => "not what it holds";

    object? IHolder.Value => held;

    public interface IUnionMembers : IHolder
    {
        static Reading<T> Create(T held) => new(held);
    }
}

public interface IHolder
{
    object? Value { get; }
}
#endif

/// <summary>
/// A hand-written union with an Equals of its own, which compares what it holds by reference.
/// </summary>
[System.Runtime.CompilerServices.Union]
public readonly struct Batch(int[] items) : IEquatable<Batch>
{
    public object? Value { get; } = items;

    public bool Equals(Batch other) => ReferenceEquals(Value, other.Value);

    public override bool Equals(object? obj) => obj is Batch other && Equals(other);

    public override int GetHashCode() => 0;
}

/// <summary>
/// A hand-written union that is also a sequence, of something other than what it holds.
/// </summary>
[System.Runtime.CompilerServices.Union]
public sealed class Tagged(object? held, params int[] tags) : IEnumerable<int>
{
    public Tagged(string held) : this(held, []) { }

    public object? Value => held;

    public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)tags).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A hand-written union that holds itself.</summary>
[System.Runtime.CompilerServices.Union]
public sealed class Loop(string name)
{
    public object? Value => this;

    public override string ToString() => name;
}

/// <summary>A union of a union.</summary>
public union Guest(Pet, string);

/// <summary>
/// Has a Value property, but isn't marked as a union, so it is read as itself.
/// </summary>
public readonly struct Boxed(object? value)
{
    public object? Value { get; } = value;
}
