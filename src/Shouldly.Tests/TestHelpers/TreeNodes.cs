using System.Collections;

namespace Shouldly.Tests.TestHelpers;

// Types that enumerate their own kind, as a tree node enumerates its children. None of them has an equality rule.

/// <summary>Defines its own equality, of its title and its sections.</summary>
public sealed class Section(string title, params Section[] sections) : IEnumerable<Section>, IEquatable<Section>
{
    public string Title { get; } = title;

    public IEnumerator<Section> GetEnumerator() => ((IEnumerable<Section>)sections).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Equals(Section? other) => other is not null && Title == other.Title && this.SequenceEqual(other);

    public override bool Equals(object? obj) => Equals(obj as Section);

    public override int GetHashCode() => Title.GetHashCode();

    public override string ToString() => sections.Length == 0 ? Title : $"{Title}({string.Join(", ", this)})";
}

/// <summary>Defines no equality, and no text of its own.</summary>
public sealed class Folder(string name, params Folder[] folders) : IEnumerable<Folder>
{
    public string Name { get; } = name;

    public IEnumerator<Folder> GetEnumerator() => ((IEnumerable<Folder>)folders).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>Holds its children as the framework collection it derives from, and adds a member.</summary>
public sealed class Menu : List<Menu>
{
    public string? Label { get; set; }
}

public interface IShape;

public sealed record Dot(int X) : IShape;

/// <summary>Enumerates its own kind, but not every shape is enumerable: a dot is a value to compare.</summary>
public sealed class Group(params IShape[] shapes) : IShape, IEnumerable<IShape>
{
    public IEnumerator<IShape> GetEnumerator() => ((IEnumerable<IShape>)shapes).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
