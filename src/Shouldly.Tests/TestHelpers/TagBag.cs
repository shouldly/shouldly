using System.Collections;

namespace Shouldly.Tests.TestHelpers;

/// <summary>
/// A string enumerable whose <c>Equals</c> compares only <see cref="Id"/>, not its string items.
/// Its equality rule is registered in <see cref="ModuleInitializer"/>.
/// </summary>
public sealed class TagBag(int id, params string[] tags) : IEnumerable<string>
{
    public int Id { get; } = id;

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)tags).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override bool Equals(object? obj) => obj is TagBag other && other.Id == Id;

    public override int GetHashCode() => Id;

    public override string ToString() => $"TagBag({Id})";
}
