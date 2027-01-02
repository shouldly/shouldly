namespace Shouldly.Equivalency;

/// <summary>
/// The engine's view of a type: its comparison strategy plus read-only accessors for members,
/// elements, and dictionary entries. The in-box implementation is reflection-based
/// (<see cref="ReflectionShapeProvider"/>); the abstraction exists so a source-generated,
/// AOT-safe provider can be swapped in without touching the engine.
/// </summary>
internal abstract class EquivalencyTypeShape
{
    public abstract Type Type { get; }

    public abstract EquivalencyNodeKind Kind { get; }

    /// <summary>
    /// For a Dictionary or Set, whether it keeps its items in an order that is part of what it is (a
    /// <c>SortedSet&lt;T&gt;</c>, an <c>OrderedDictionary</c>), rather than an accident of how it stores them (a
    /// <c>HashSet&lt;T&gt;</c>). Against a Sequence, only the first kind has an order to compare.
    /// </summary>
    public abstract bool KeepsAnOrder { get; }

    /// <summary>
    /// Whether the type defines equality of its own (<see cref="IEquatable{T}"/> or an <see cref="object.Equals(object)"/>
    /// override), which <c>ShouldBe</c> compares it by. A Complex node is still compared member by member; this lets a
    /// failure say when the type's own equality would have called the two values equal.
    /// </summary>
    public abstract bool DefinesEquality { get; }

    /// <summary>
    /// Whether the type is a record, whose equality the compiler writes from its members. Such equality says nothing
    /// of the type that comparing the members doesn't say in more detail.
    /// </summary>
    public abstract bool IsRecord { get; }

    /// <summary>
    /// Public instance fields and readable, non-indexer properties: all of them for a Complex node, and for a
    /// Dictionary, Set or Sequence node only the state it holds beyond its items: the members a type adds to the
    /// framework collection class it derives from, and a grouping's key (#1431).
    /// </summary>
    public abstract IReadOnlyList<EquivalencyMemberShape> Members { get; }

    /// <summary>
    /// Whether <see cref="FindMember"/> can tell. A provider with a closed set of shapes may know how a collection holds
    /// its items and nothing of its members.
    /// </summary>
    public virtual bool KnowsMembers => true;

    /// <summary>
    /// Finds the member an expectation asks for on a value of this type. For a collection type this looks beyond
    /// <see cref="Members"/>, at every public member: which of its own members a collection is compared by is a
    /// question for the expectation's type, not for the type of the value it is compared with.
    /// </summary>
    public abstract EquivalencyMemberShape? FindMember(string name);

    /// <summary>
    /// The declared element type of a Sequence or Set, when statically known. Like <see cref="KeyType"/>,
    /// <see cref="ValueType"/> and <see cref="EquivalencyMemberShape.DeclaredType"/>, it doesn't decide how an
    /// element is compared: an element is compared by the shape of its own type, and this is passed to
    /// <see cref="IEquivalencyShapeProvider.GetShape"/> alongside it.
    /// </summary>
    public abstract Type? ElementType { get; }

    /// <summary>The declared key type of a Dictionary, when statically known.</summary>
    public abstract Type? KeyType { get; }

    /// <summary>The declared value type of a Dictionary, when statically known.</summary>
    public abstract Type? ValueType { get; }

    /// <summary>Enumerates the entries of a Dictionary instance of this shape's type.</summary>
    public abstract IEnumerable<KeyValuePair<object?, object?>> GetEntries(object instance);

    /// <summary>
    /// Enumerates the elements of a Sequence, Set or Dictionary instance of this shape's type.
    /// Defaults to <see cref="TypeExtensions.TryGetEnumerable"/>; source-generated shapes for
    /// non-<see cref="IEnumerable"/> sequences (such as <see cref="ReadOnlyMemory{T}"/> or
    /// <see cref="System.Buffers.ReadOnlySequence{T}"/>) can override this to avoid reflection.
    /// </summary>
    public virtual IEnumerable GetElements(object instance) =>
        instance.TryGetEnumerable(out var enumerable)
            ? enumerable
            : throw new InvalidOperationException($"Cannot enumerate elements of collection type {Type.FullName}.");
}

/// <summary>A single readable member (public instance field or property) of a Complex node.</summary>
internal abstract class EquivalencyMemberShape
{
    public abstract string Name { get; }

    /// <summary>The member's declared (compile-time) type (see <see cref="EquivalencyTypeShape.ElementType"/>).</summary>
    public abstract Type DeclaredType { get; }

    public abstract object? GetValue(object instance);

    /// <summary>
    /// Compares this member on two instances of the same runtime type without boxing when supported.
    /// Returns <c>true</c> if the member was read and compared; when <paramref name="areEqual"/> is
    /// <c>false</c>, <paramref name="actualValue"/> and <paramref name="expectedValue"/> hold the
    /// already-read values (or <paramref name="actualException"/> / <paramref name="expectedException"/>
    /// hold any exception thrown while reading), so each member is read at most once.
    /// </summary>
    public virtual bool TryCompareSameType(
        object actual,
        object expected,
        bool boxOnMismatch,
        out bool areEqual,
        out object? actualValue,
        out object? expectedValue,
        out Exception? actualException,
        out Exception? expectedException)
    {
        areEqual = false;
        actualValue = null;
        expectedValue = null;
        actualException = null;
        expectedException = null;
        return false;
    }
}
