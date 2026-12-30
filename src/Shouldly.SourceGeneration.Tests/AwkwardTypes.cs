using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Text.RegularExpressions;

[assembly: GenerateEquivalencyShape(typeof(Match))]
[assembly: GenerateEquivalencyShape(typeof(Exception))]
[assembly: GenerateEquivalencyShape(typeof(List<int>))]
[assembly: GenerateEquivalencyShape(typeof(System.Dynamic.ExpandoObject))]
[assembly: GenerateEquivalencyShape(typeof(Shouldly.SourceGeneration.Tests.@namespace.@class))]
[assembly: GenerateEquivalencyShape(typeof(Shouldly.SourceGeneration.Tests.Generic<int, string>.Inner<Dictionary<string, int[]>>))]

// The types here are written to be hard to generate a shape for. ShapeParityTests holds each to what reflection says.
namespace Shouldly.SourceGeneration.Tests.@namespace
{
    public class @class
    {
        public int @event { get; set; }
        public string? @record;
    }
}

namespace Shouldly.SourceGeneration.Tests
{
    public class Generic<T, U>
    {
        public class Inner<V>
        {
            public T? First { get; set; }
            public U? Second { get; set; }
            public V? Third { get; set; }
        }
    }

    public class Base
    {
        public int BaseField;
        public virtual string? Overridden { get; set; }
        public object? Shadowed { get; set; }
        public string ShadowedByAField => "";
        public int ShadowedByAMethod => 1;
        public virtual int GetterHidden { get; set; }
        public static int Static { get; set; }
        public const int Constant = 1;
    }

    [GenerateEquivalencyShape]
    public class Derived : Base
    {
        public int DerivedField;
        public override string? Overridden { get; set; }
        public new int Shadowed { get; set; }
        public new int ShadowedByAField;
        public new int ShadowedByAMethod() => 2;
        public override int GetterHidden { set { } }
        public int this[int index] => index;
        public int WriteOnly { set { } }
    }

    [GenerateEquivalencyShape]
    public class Accessors
    {
        public int PrivateGetter { private get; set; }
        public int InternalGetter { internal get; set; }
        public int PrivateSetter { get; private set; }

        [Obsolete("Warns")]
        public int Obsolete { get; set; }

        [Obsolete("Fails the build", error: true)]
        public int ObsoleteAsError { get; set; }

        [System.Diagnostics.CodeAnalysis.Experimental("TEST001")]
        public int Experimental { get; set; }

        private int _byRef;
        public ref int ByRef => ref _byRef;
        public ReadOnlySpan<char> Span => "";
        public unsafe int* Pointer { get; set; }
        internal int Internal { get; set; }
        protected int Protected { get; set; }
    }

    [Obsolete("Fails the build", error: true)]
    [GenerateEquivalencyShape]
    public class ObsoleteType
    {
        public int Value { get; set; }
    }

    [GenerateEquivalencyShape]
    public class ManyKinds
    {
        public int? Nullable { get; set; }
        public DayOfWeek? NullableEnum { get; set; }
        public dynamic? Dynamic { get; set; }
        public List<dynamic>? Dynamics { get; set; }
        public (int Count, string Name) NamedTuple { get; set; }
        public (int, int, int, int, int, int, int, int Eighth, string Ninth) LongTuple { get; set; }
        public Tuple<int, List<string>>? ReferenceTuple { get; set; }
        public int[][,]? Jagged { get; set; }
        public nint Native { get; set; }
        public Func<int>? Delegate { get; set; }
        public Memory<byte> Memory { get; set; }
        public ILookup<string, int>? Lookup { get; set; }
        public Dictionary<string, KeyValuePair<int, Derived>>? Entries { get; set; }
        public Lazy<int>? Lazy { get; set; }
    }

    [GenerateEquivalencyShape]
    public record RecordClass(int Id, string Name);

    [GenerateEquivalencyShape]
    public record DerivedRecord(int Id, string Name, int Extra) : RecordClass(Id, Name);

    [GenerateEquivalencyShape]
    public readonly record struct RecordStruct(int Id);

    [GenerateEquivalencyShape]
    public record RecordWithItsOwnEquality(int Id)
    {
        public virtual bool Equals(RecordWithItsOwnEquality? other) => other is not null;
        public override int GetHashCode() => 0;
    }

    [GenerateEquivalencyShape]
    public class EquatableToItsBase : Base, IEquatable<Base>
    {
        public bool Equals(Base? other) => true;
    }

    [GenerateEquivalencyShape]
    public class EquatableToAnother : IEquatable<string>
    {
        public int Id { get; set; }
        public bool Equals(string? other) => true;
    }

    [GenerateEquivalencyShape]
    public sealed class ValueWithNoMembers(int value)
    {
        private readonly int _value = value;
        public override bool Equals(object? obj) => obj is ValueWithNoMembers other && other._value == _value;
        public override int GetHashCode() => _value;
    }

    // Neither overrides Equals(object).
    [GenerateEquivalencyShape]
    public struct EqualsByReference(int value)
    {
        private readonly int _value = value;
        public bool Equals(ref object other) => _value == 0;
    }

    [GenerateEquivalencyShape]
    public class GenericEqualsOverload(int id) : IEquatable<GenericEqualsOverload>
    {
        public int Id { get; } = id;
        public bool Equals(GenericEqualsOverload? other) => other?.Id == Id;
        public bool Equals<TComparer>(GenericEqualsOverload? other)
            where TComparer : IEqualityComparer<GenericEqualsOverload>, new() => new TComparer().Equals(this, other);
        public override bool Equals(object? obj) => Equals(obj as GenericEqualsOverload);
        public override int GetHashCode() => Id;
    }

    [GenerateEquivalencyShape]
    public record RecordWithAGenericEqualsOverload(int Id)
    {
        public bool Equals<TComparer>(RecordWithAGenericEqualsOverload? other)
            where TComparer : IEqualityComparer<RecordWithAGenericEqualsOverload>, new() => new TComparer().Equals(this, other);
    }

    // Overrides nothing.
    [GenerateEquivalencyShape]
    public class GenericEqualsOfObject
    {
        public int Id { get; set; }
        public bool Equals<TComparer>(object? obj)
            where TComparer : IEqualityComparer<object>, new() => new TComparer().Equals(this, obj);
    }

    public interface ITag<out T>;

    [GenerateEquivalencyShape]
    public class EquatableToTwoInterfaces : ITag<string>, ICloneable, IEquatable<ITag<string>>, IEquatable<ICloneable>
    {
        public int Id { get; set; }
        public bool Equals(ITag<string>? other) => true;
        public bool Equals(ICloneable? other) => true;
        public object Clone() => this;
    }

    [GenerateEquivalencyShape]
    public class EquatableToAVariantOfItsInterface : ITag<string>, IEquatable<ITag<object>>
    {
        public bool Equals(ITag<object>? other) => true;
    }

    [GenerateEquivalencyShape]
    public class Empty;

    [GenerateEquivalencyShape]
    public class PagedList : List<int>
    {
        public int Total { get; set; }
        public new int Count => base.Count;
    }

    [GenerateEquivalencyShape]
    public class NamedDictionary : Dictionary<string, Derived>
    {
        public string? Name { get; set; }
    }

    [GenerateEquivalencyShape]
    public class NamedSortedSet : SortedSet<string>
    {
        public string? Name { get; set; }
    }

    [GenerateEquivalencyShape]
    public class ObservedOrders : ObservableCollection<RecordClass>
    {
        public string? Name { get; set; }
    }

    [GenerateEquivalencyShape]
    public class NamedValues : NameValueCollection
    {
        public string? Name { get; set; }
    }

    [GenerateEquivalencyShape]
    public class WrittenSequence : IEnumerable<int>
    {
        public string? NotCompared { get; set; }
        public IEnumerator<int> GetEnumerator() => Enumerable.Range(1, 3).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    // Not an IDictionary, so its entries are read by the types of its keys and values.
    [GenerateEquivalencyShape]
    public class WrittenDictionary : IReadOnlyDictionary<string, int>
    {
        private readonly Dictionary<string, int> _items = new() { ["a"] = 1, ["b"] = 2 };
        public int this[string key] => _items[key];
        public IEnumerable<string> Keys => _items.Keys;
        public IEnumerable<int> Values => _items.Values;
        public int Count => _items.Count;
        public bool ContainsKey(string key) => _items.ContainsKey(key);
        public bool TryGetValue(string key, out int value) => _items.TryGetValue(key, out value);
        public IEnumerator<KeyValuePair<string, int>> GetEnumerator() => _items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [GenerateEquivalencyShape]
    public class WrittenGrouping : List<int>, IGrouping<string, int>
    {
        public string Key => "key";
    }

    public class Growing<T>
    {
        public T? Value { get; set; }
    }

    // A type that refers to an ever deeper type.
    public class Endless<T>
    {
        public T? Value { get; set; }
        public Endless<List<T>>? Next { get; set; }
    }

    [GenerateEquivalencyShape]
    file class FileLocal
    {
        public int Id { get; set; }
        public FileLocal? Next { get; set; }
    }

    public class HoldsPrivateTypes
    {
        public static object[] Values =>
        [
            new PrivateClass { Id = 1, Struct = new() { X = 2, Y = 3 }, Structs = [new() { X = 4 }] },
            new PrivateStruct { X = 5, Y = 6 },
            new PrivateList { Total = 7 },
            new PrivateGeneric<PrivateClass> { Value = new() { Id = 8 } },
            new FileLocal { Id = 9, Next = new() { Id = 10 } }
        ];

        [GenerateEquivalencyShape]
        private class PrivateClass : Base
        {
            public int Id { get; set; }
            public PrivateStruct Struct { get; set; }
            public List<PrivateStruct>? Structs { get; set; }
        }

        [GenerateEquivalencyShape]
        private struct PrivateStruct
        {
            public int X { get; set; }
            public int Y;
        }

        [GenerateEquivalencyShape]
        private class PrivateList : List<PrivateClass>
        {
            public int Total { get; set; }
        }

        private class PrivateGeneric<T>
        {
            public T? Value { get; set; }
        }

        [Fact]
        public void PrivateTypesAreFoundFromTheCallThatComparesThem()
        {
            new PrivateGeneric<PrivateClass> { Value = new() { Id = 8 } }
                .ShouldBeEquivalentTo(new PrivateGeneric<PrivateClass> { Value = new() { Id = 8 } });

            (1, new PrivateStruct { X = 1, Y = 2 }).ShouldBeEquivalentTo((1, new PrivateStruct { X = 1, Y = 2 }));
            Should.Throw<ShouldAssertException>(() =>
                    (1, new PrivateStruct { X = 1, Y = 2 }).ShouldBeEquivalentTo((1, new PrivateStruct { X = 1, Y = 3 })))
                .Message.ShouldContain("Item2");

            Should.Throw<ShouldAssertException>(() =>
                new PrivateGeneric<PrivateStruct> { Value = new() { X = 1, Y = 2 } }
                    .ShouldBeEquivalentTo(new PrivateGeneric<PrivateStruct> { Value = new() { X = 1, Y = 3 } }));
        }
    }
}
