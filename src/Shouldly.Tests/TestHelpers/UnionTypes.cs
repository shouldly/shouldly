namespace Shouldly.Tests.TestHelpers;

public record class Cat(string Name);

public record class Dog(string Name);

public union Pet(Cat, Dog);

public union IdOrName(int, string);

// Has an equality rule, in ModuleInitializer.
public union Label(string, int);

// Doesn't implement IUnion.
[System.Runtime.CompilerServices.Union]
public sealed class Outcome
{
    public Outcome(int? value) => Value = value;

    public Outcome(string? value) => Value = value;

    public object? Value { get; }
}

#if NET
// C# reads the members of the nested interface in place of the union's own.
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

[System.Runtime.CompilerServices.Union]
public readonly struct Batch(int[] items) : IEquatable<Batch>
{
    public object? Value { get; } = items;

    public bool Equals(Batch other) => ReferenceEquals(Value, other.Value);

    public override bool Equals(object? obj) => obj is Batch other && Equals(other);

    public override int GetHashCode() => 0;
}

// A sequence of something other than what it holds.
[System.Runtime.CompilerServices.Union]
public sealed class Tagged(object? held, params int[] tags) : IEnumerable<int>
{
    public Tagged(string held) : this(held, []) { }

    public object? Value => held;

    public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)tags).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

[System.Runtime.CompilerServices.Union]
public sealed class Loop(string name)
{
    public object? Value => this;

    public override string ToString() => name;
}

public union Guest(Pet, string);

// Has a Value, but isn't a union.
public readonly struct Boxed(object? value)
{
    public object? Value { get; } = value;
}
