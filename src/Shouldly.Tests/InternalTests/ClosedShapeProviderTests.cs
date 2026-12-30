using System.Collections;
using System.Runtime.CompilerServices;
using System.Text;
using Shouldly.Equivalency;

namespace Shouldly.Tests.InternalTests;

/// <summary>
/// What <c>ShouldBeEquivalentTo</c> does must also be possible for a shape provider that uses no reflection and knows
/// only the types it was written for, as a source-generated one would. These tests run the engine over such a
/// provider, written by hand, and hold it to the reflection provider's results.
/// </summary>
public class ClosedShapeProviderTests
{
    private static readonly IEquivalencyShapeProvider Closed = new ClosedShapeProvider(
        new LeafShape<string>(),
        new LeafShape<double>(),
        new LeafShape<int>(),
        new ComplexShape<MeasuredLength>(
            new Member<MeasuredLength, double>("Value", length => length.Value),
            new Member<MeasuredLength, string>("Unit", length => length.Unit)),
        new ComplexShape<NothingToCompare>(),
        new ComplexShape<Shape>(new Member<Shape, string?>("Label", shape => shape.Label)),
        new ComplexShape<Circle>(
            new Member<Circle, string?>("Label", circle => circle.Label),
            new Member<Circle, double>("Radius", circle => circle.Radius)),
        new ComplexShape<Drawing>(
            new Member<Drawing, Shape?>("Main", drawing => drawing.Main),
            new Member<Drawing, IEnumerable<Shape>?>("Shapes", drawing => drawing.Shapes),
            new Member<Drawing, IEnumerable<string>?>("Tags", drawing => drawing.Tags)),
        new SequenceShape<IEnumerable<Shape>, Shape>(),
        new SequenceShape<List<Shape>, Shape>(),
        new SequenceShape<List<List<Shape>>, List<Shape>>(),
        new SequenceShape<List<Drawing>, Drawing>(),
        new DictionaryShape<Shape, int>(),
        new DictionaryShape<Shape, List<Shape>>(),
        new SequenceShape<IEnumerable<string>, string>(),
        new SequenceShape<Node[], Node>(),
        new SequenceShape<int[], int>(),
        new ReadOnlyMemorySequenceShape<int>(),
        new SetShape<HashSet<string>, string>(keepsAnOrder: false),
        new SetShape<SortedSet<string>, string>(keepsAnOrder: true),
        new OpaqueShape<StringBuilder>());

    public static TheoryData<string> Providers => ["closed", "reflection"];

    [Theory]
    [MemberData(nameof(Providers))]
    public void ComparesAValueByTheMembersOfItsOwnType(string provider)
    {
        var actual = new Drawing { Main = new Circle { Label = "c", Radius = 1 } };

        Compare(provider, actual, new Drawing { Main = new Circle { Label = "c", Radius = 1 } });
        Should.Throw<ShouldAssertException>(() =>
                Compare(provider, actual, new Drawing { Main = new Circle { Label = "c", Radius = 500 } }))
            .Message.ShouldContain("Radius [System.Double]");
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void ComparesTheItemsOfABaseTypedCollectionByTheirOwnTypes(string provider)
    {
        var actual = new Drawing { Shapes = new List<Shape> { new Circle { Label = "c", Radius = 1 }, new() { Label = "s" } } };

        Compare(provider, actual, new Drawing { Shapes = new List<Shape> { new Circle { Label = "c", Radius = 1 }, new() { Label = "s" } } });
        Should.Throw<ShouldAssertException>(() =>
                Compare(provider, actual, new Drawing { Shapes = new List<Shape> { new Circle { Label = "c", Radius = 2 }, new() { Label = "s" } } }))
            .Message.ShouldContain("Radius [System.Double]");
    }

    // A LINQ iterator's type can't be known ahead of time. Held as an IEnumerable<Shape> it is no more than its
    // items, so the provider shapes it as the type it is declared as.
    [Theory]
    [MemberData(nameof(Providers))]
    public void ComparesACollectionItCannotKnowAsTheTypeItIsDeclaredAs(string provider)
    {
        var circles = new[] { new Circle { Label = "a", Radius = 1 }, new Circle { Label = "b", Radius = 2 } };
        var actual = new Drawing { Shapes = circles.Where(_ => true) };

        Compare(provider, actual, new Drawing { Shapes = circles.Select(circle => new Circle { Label = circle.Label, Radius = circle.Radius }) });
        Should.Throw<ShouldAssertException>(() =>
            Compare(provider, actual, new Drawing { Shapes = circles.Select(circle => new Circle { Label = circle.Label, Radius = 9 }) }));
    }

    // Whether a set keeps an order of its own is for its shape to say.
    [Theory]
    [MemberData(nameof(Providers))]
    public void ComparesASetWithAListInOrderOnlyWhenTheSetKeepsOne(string provider)
    {
        Compare(provider, new Drawing { Tags = new HashSet<string> { "b", "a" } }, new Drawing { Tags = ["a", "b"] });
        Compare(provider, new Drawing { Tags = ["b", "a"] }, new Drawing { Tags = new HashSet<string> { "a", "b" } });
        Compare(provider, new Drawing { Tags = new SortedSet<string> { "b", "a" } }, new Drawing { Tags = ["a", "b"] });

        Should.Throw<ShouldAssertException>(() =>
            Compare(provider, new Drawing { Tags = new SortedSet<string> { "b", "a" } }, new Drawing { Tags = ["b", "a"] }));
    }

    // The provider must not fall back on the declared type here: a Shape's members are fewer than a Square's, and
    // the comparison would pass with the squares' sides different.
    [Fact]
    public void ThrowsForAValueWhoseTypeHasNoShape()
    {
        var actual = new Drawing { Main = new Square { Label = "s", Side = 1 } };

        var exception = Should.Throw<NotSupportedException>(() =>
            Compare("closed", actual, new Drawing { Main = new Square { Label = "s", Side = 2 } }));

        exception.Message.ShouldContain("ClosedShapeProviderTests+Square");
        exception.Message.ShouldContain("Main");
    }

    // A mock's type is made at run time, so it can never have a shape, but a test often has the same mock on both
    // sides (#1539). Nothing in the closed provider knows a Square.
    [Theory]
    [MemberData(nameof(Providers))]
    public void ComparesAnObjectWithItselfWithoutAShape(string provider)
    {
        var square = new Square { Label = "s", Side = 1 };
        var other = new Square { Label = "o", Side = 2 };

        Compare(provider, square, square);
        Compare(provider, new Drawing { Main = square }, new Drawing { Main = square });
        Compare(provider, new Drawing { Shapes = new List<Shape> { square, other } }, new Drawing { Shapes = new List<Shape> { square, other } });
    }

    // Finding each item's partner mustn't need a shape either, whatever order the items are in.
    [Theory]
    [MemberData(nameof(Providers))]
    public void PairsTheSameInstancesInAnyOrderWithoutAShape(string provider)
    {
        var square = new Square { Label = "s", Side = 1 };
        var other = new Square { Label = "o", Side = 2 };
        var ignoreOrder = new EquivalencyOptions { IgnoreOrder = true };

        Compare(provider,
            new Drawing { Shapes = new List<Shape> { square, other, square } },
            new Drawing { Shapes = new List<Shape> { other, square, square } },
            ignoreOrder);

        // Items that do have a shape are still matched by it, among those that are left.
        Compare(provider,
            new Drawing { Shapes = new List<Shape> { square, new Circle { Label = "c", Radius = 1 }, other } },
            new Drawing { Shapes = new List<Shape> { new Circle { Label = "c", Radius = 1 }, other, square } },
            ignoreOrder);
    }

    // A pair that can't be compared mustn't stop the search for pairs that can. The circles are equivalent keys, and
    // only pairing each with the other's entry works.
    [Theory]
    [MemberData(nameof(Providers))]
    public void TriesOtherPairingsWhenOneNeedsAMissingShape(string provider)
    {
        Circle first = new() { Label = "c", Radius = 1 }, second = new() { Label = "c", Radius = 1 };
        var squares = new List<Shape> { new Square { Label = "s", Side = 1 } };
        var others = new List<Shape> { new Square { Label = "o", Side = 2 } };
        var expected = new Dictionary<Shape, List<Shape>> { [first] = squares, [second] = others };

        Compare(provider, new Dictionary<Shape, List<Shape>> { [second] = squares, [first] = others }, expected);
        Compare(provider, new Dictionary<Shape, List<Shape>> { [first] = others, [second] = squares }, expected);
    }

    // What can be compared may be enough to know that the collections differ, and then the failure says how.
    [Theory]
    [MemberData(nameof(Providers))]
    public void ReportsADifferenceThatNoMissingShapeCouldExplain(string provider)
    {
        var square = new Square { Label = "s", Side = 1 };
        var other = new Square { Label = "o", Side = 2 };

        Should.Throw<ShouldAssertException>(() => Compare(provider,
                new Dictionary<Shape, int> { [square] = 1, [other] = 2 },
                new Dictionary<Shape, int> { [other] = 4, [square] = 3 }))
            .Message.Replace("\r\n", "\n").ShouldContain("Expected value to be\n4\n    but was\n2");

        // No two of the values are equal, so it doesn't matter whether any of the keys are.
        Should.Throw<ShouldAssertException>(() => Compare(provider,
            new Dictionary<Shape, int> { [square] = 1, [other] = 2 },
            new Dictionary<Shape, int> { [new Square { Side = 3 }] = 3, [new Square { Side = 4 }] = 4 }));

        // Nor does it when one has more entries than the other.
        var one = new Dictionary<Shape, int> { [new Square { Side = 3 }] = 1 };
        var two = new Dictionary<Shape, int> { [square] = 1, [other] = 1 };
        Should.Throw<ShouldAssertException>(() => Compare(provider, one, two));
        Should.Throw<ShouldAssertException>(() => Compare(provider, two, one));

        Should.Throw<ShouldAssertException>(() => Compare(provider,
            new Drawing { Shapes = new List<Shape> { square, new Circle { Radius = 1 } } },
            new Drawing { Shapes = new List<Shape> { new Circle { Radius = 2 }, new Circle { Radius = 3 } } },
            new EquivalencyOptions { IgnoreOrder = true }));
    }

    // When the answer depends on a pair that can't be compared, there is none to give.
    [Fact]
    public void ThrowsWhenAnUnorderedComparisonDependsOnAMissingShape()
    {
        var square = new Square { Label = "s", Side = 1 };
        var ignoreOrder = new EquivalencyOptions { IgnoreOrder = true };

        Should.Throw<NotSupportedException>(() => Compare("closed",
                new Drawing { Shapes = new List<Shape> { square, new Square { Side = 2 } } },
                new Drawing { Shapes = new List<Shape> { new Square { Side = 2 }, square } },
                ignoreOrder))
            .Message.ShouldContain("ClosedShapeProviderTests+Square");

        // The same one level down, where the lists are themselves candidates for a pair.
        Should.Throw<NotSupportedException>(() => Compare("closed",
            new List<List<Shape>> { new() { new Square { Side = 2 } } },
            new List<List<Shape>> { new() { new Square { Side = 2 } } },
            ignoreOrder));

        // Two mocks as keys, with their values swapped: equivalent only if the mocks are.
        var other = new Square { Label = "s", Side = 1 };
        Should.Throw<NotSupportedException>(() => Compare("closed",
            new Dictionary<Shape, int> { [square] = 1, [other] = 2 },
            new Dictionary<Shape, int> { [square] = 2, [other] = 1 }));
    }

    // Candidates are compared without keeping track of where, so the place has to be found again for the message.
    [Fact]
    public void SaysWhereAnUnorderedComparisonNeededAMissingShape()
    {
        static List<Drawing> Drawings() => [new() { Main = new Square { Side = 1 } }];

        Should.Throw<NotSupportedException>(() =>
                Compare("closed", Drawings(), Drawings(), new EquivalencyOptions { IgnoreOrder = true }))
            .Message.ShouldContain("ClosedShapeProviderTests+Drawing] > Main)");
    }

    // An equality rule decides before anything else does, even for one object.
    [Theory]
    [MemberData(nameof(Providers))]
    public void AsksAnEqualityRuleAboutAnObjectComparedWithItself(string provider)
    {
        var square = new Square { Label = "s", Side = 1 };
        var neverEqual = new EquivalencyOptions { IgnoreOrder = true }.UseEquality<Square>((_, _) => false);

        Should.Throw<ShouldAssertException>(() => Compare(provider, square, square, neverEqual))
            .Message.ShouldContain("the equality rule for Square says they are not equal");
        Should.Throw<ShouldAssertException>(() => Compare(provider,
            new Drawing { Shapes = new List<Shape> { square } },
            new Drawing { Shapes = new List<Shape> { square } },
            neverEqual));
    }

    // Whether two values share a box is an accident of how they got here, so it mustn't change the outcome.
    [Theory]
    [MemberData(nameof(Providers))]
    public void ComparesABoxedValueWithItselfAsItWouldACopy(string provider)
    {
        object nothingToCompare = new NothingToCompare();
        Should.Throw<ShouldAssertException>(() => Compare(provider, nothingToCompare, new NothingToCompare()));
        Should.Throw<ShouldAssertException>(() => Compare(provider, nothingToCompare, nothingToCompare));

        object nan = double.NaN;
        Compare(provider, nan, double.NaN);
        Compare(provider, nan, nan);
    }

    // An equality rule is a delegate looked up by the values' types, so it needs no shape: not for the type it
    // covers (Node's, registered in ModuleInitializer), which the closed provider has never heard of.
    [Theory]
    [MemberData(nameof(Providers))]
    public void ComparesValuesAnEqualityRuleCoversWithoutAShape(string provider)
    {
        Compare(provider, new Leaf("a"), new Leaf("a"));
        Compare(provider, new Node[] { new Leaf("a"), new Branch(new Leaf("b")) }, new Node[] { new Leaf("a"), new Branch(new Leaf("b")) });

        Should.Throw<ShouldAssertException>(() => Compare(provider, new Leaf("a"), new Leaf("b")));
        Should.Throw<ShouldAssertException>(() =>
                Compare(provider, new Node[] { new Leaf("a"), new Branch(new Leaf("b")) }, new Node[] { new Leaf("a"), new Branch(new Leaf("c")) }))
            .Message.ShouldContain("the equality rule for Node says they are not equal");
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void ComparesNonEnumerableSequencesThroughGetElements(string provider)
    {
        Compare(provider, new ReadOnlyMemory<int>([1, 2]), new ReadOnlyMemory<int>([1, 2]));
        Compare(provider, new ReadOnlyMemory<int>([1, 2]), new[] { 1, 2 });
        Compare(provider, new[] { 1, 2 }, new ReadOnlyMemory<int>([1, 2]));
        // Memory<int> has no shape in the closed provider, exercising the TryGetEnumerable fallback for actual.
        Compare(provider, new Memory<int>([1, 2]), new[] { 1, 2 });

        Should.Throw<ShouldAssertException>(() =>
                Compare(provider, new ReadOnlyMemory<int>([1, 2]), new ReadOnlyMemory<int>([1, 3])))
            .Message.ShouldContain("Element [1]");
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void RefusesOpaqueTypesWithGuidance(string provider)
    {
        var sb = new StringBuilder("abc");
        Compare(provider, sb, sb);

        Should.Throw<ShouldAssertException>(() =>
                Compare(provider, new StringBuilder("abc"), new StringBuilder("xyz")))
            .Message.ShouldContain("Cannot compare members of");
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void ComparesAStructWithItsOwnEqualityByItsMembers(string provider)
    {
        Compare(provider, MeasuredLength.Meters(1), MeasuredLength.Meters(1));

        // Equal by its own Equals, but its members differ.
        Should.Throw<ShouldAssertException>(() =>
                Compare(provider, MeasuredLength.Meters(1), MeasuredLength.Centimeters(100)))
            .Message.ShouldContain("Unit");

        Compare(provider, MeasuredLength.Meters(1), MeasuredLength.Meters(1.001),
            new EquivalencyOptions().UseEquality<double>((expected, actual) => Math.Abs(expected - actual) < 0.01));
    }

    // The class a proxy stands in for has a shape, but the proxy can't have one. So whether it has a member that the
    // class lacks isn't known, and saying that it has none could be wrong.
    [Fact]
    public void ThrowsWhenAProxyMayHaveTheMemberAskedFor()
    {
        Compare("closed", ShapeProxy("c", radius: 1), new Shape { Label = "c" });
        Compare("reflection", ShapeProxy("c", radius: 1), new Circle { Label = "c", Radius = 1 });

        var message = Should.Throw<NotSupportedException>(() =>
            Compare("closed", ShapeProxy("c", radius: 1), new Circle { Label = "c", Radius = 1 })).Message;
        message.ShouldContain("no generated shape for ShapeProxy");
        message.ShouldContain("Radius");
    }

    [Fact]
    public void ThrowsWhenAnUnorderedMatchDependsOnAMemberAProxyMayHave()
    {
        var ignoreOrder = new EquivalencyOptions { IgnoreOrder = true };

        Should.Throw<NotSupportedException>(() => Compare("closed",
            new List<Shape> { ShapeProxy("c", radius: 1) },
            new List<Shape> { new Circle { Label = "c", Radius = 1 } },
            ignoreOrder));

        // The labels differ, whatever else the proxy has.
        Should.Throw<ShouldAssertException>(() => Compare("closed",
            new List<Shape> { ShapeProxy("a", radius: 1) },
            new List<Shape> { new Circle { Label = "c", Radius = 1 } },
            ignoreOrder));
    }

    // The generated shapes' provider can tell that a List<int> is a sequence without its being registered, but not what
    // members it has. That too is unknown, rather than the end of the comparison, while there are other pairs to try.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TriesOtherPairsWhenTheMembersOfACollectionAreNotKnown(bool isProxy)
    {
        EquivalencyShapeRegistry.AddComplex(typeof(Counted), EquivalencyShapeTraits.None,
            new EquivalencyShapeMember(nameof(Counted.Count), typeof(int), counted => ((Counted)counted).Count));
        var list = isProxy
            ? RuntimeType.Create(RuntimeType.Deriving(typeof(List<int>), "ListProxy", "Added", typeof(string)), "Added", "a")
            : new List<int>();
        var counted = new Counted();

        CompareRegistered(new[] { list, counted }, new[] { counted, list });

        // Here the only pair there is can't be compared.
        Should.Throw<NotSupportedException>(() => CompareRegistered(new[] { list }, new object[] { counted }))
            .Message.ShouldContain("to read 'Count' from");
        Should.Throw<NotSupportedException>(() => CompareRegistered(list, counted))
            .Message.ShouldContain("to read 'Count' from");

        static void CompareRegistered(object actual, object expected) =>
            EquivalencyComparison.Assert(actual, expected, new() { IgnoreOrder = true }, null, "actual", RegisteredShapeProvider.Instance);
    }

    private class Counted
    {
        public int Count { get; set; }
    }

    private static readonly Type ShapeProxyType = RuntimeType.Deriving(typeof(Shape), "ShapeProxy", "Radius", typeof(double));

    private static Shape ShapeProxy(string label, double radius)
    {
        var proxy = (Shape)RuntimeType.Create(ShapeProxyType, "Radius", radius);
        proxy.Label = label;
        return proxy;
    }

    private static void Compare(string provider, object actual, object expected, EquivalencyOptions? options = null) =>
        EquivalencyComparison.Assert(
            actual,
            expected,
            options ?? new(),
            customMessage: null,
            actualExpression: "actual",
            provider == "closed" ? Closed : ReflectionShapeProvider.Instance);

    // Public, so that a type made at run time can derive from it.
    public class Shape
    {
        public string? Label { get; set; }
    }

    private class Circle : Shape
    {
        public double Radius { get; set; }
    }

    private class Square : Shape
    {
        public double Side { get; set; }
    }

    private struct NothingToCompare;

    private class Drawing
    {
        public Shape? Main { get; set; }
        public IEnumerable<Shape>? Shapes { get; set; }
        public IEnumerable<string>? Tags { get; set; }
    }

    /// <summary>A provider of the shapes it is given and no others, each written out as a generator would emit it.</summary>
    private sealed class ClosedShapeProvider(params EquivalencyTypeShape[] shapes) : IEquivalencyShapeProvider
    {
        private readonly Dictionary<Type, EquivalencyTypeShape> _shapes = shapes.ToDictionary(shape => shape.Type);

        public EquivalencyTypeShape? GetShape(Type type, Type? declaredType = null)
        {
            if (_shapes.TryGetValue(type, out var shape))
                return shape;

            // One of .NET's own collections, or one the compiler made for a collection expression, held as a
            // collection type there is a shape for: its items are all there is to it, and the declared type's shape
            // reads them.
            return declaredType is not null &&
                   (type.Namespace?.StartsWith("System", StringComparison.Ordinal) == true ||
                    type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)) &&
                   _shapes.TryGetValue(declaredType, out var declaredShape) &&
                   declaredShape.Kind == EquivalencyNodeKind.Sequence
                ? declaredShape
                : null;
        }
    }

    private abstract class ShapeOf<T>(EquivalencyNodeKind kind) : EquivalencyTypeShape
    {
        public override Type Type => typeof(T);
        public override EquivalencyNodeKind Kind => kind;
        public override bool KeepsAnOrder => false;
        public override bool DefinesEquality => false;
        public override bool IsRecord => false;
        public override IReadOnlyList<EquivalencyMemberShape> Members => [];
        public override EquivalencyMemberShape? FindMember(string name) => null;
        public override Type? ElementType => null;
        public override Type? KeyType => null;
        public override Type? ValueType => null;
        public override IEnumerable<KeyValuePair<object?, object?>> GetEntries(object instance) => throw new NotSupportedException();
    }

    private readonly struct MeasuredLength : IEquatable<MeasuredLength>
    {
        private readonly double _meters;

        private MeasuredLength(double value, string unit, double meters)
        {
            Value = value;
            Unit = unit;
            _meters = meters;
        }

        public static MeasuredLength Meters(double value) => new(value, "m", value);
        public static MeasuredLength Centimeters(double value) => new(value, "cm", value / 100.0);

        public double Value { get; }
        public string Unit { get; }

        public bool Equals(MeasuredLength other) => _meters.Equals(other._meters);
        public override bool Equals(object? obj) => obj is MeasuredLength other && Equals(other);
        public override int GetHashCode() => _meters.GetHashCode();
        public override string ToString() => $"{Value} {Unit}";
    }

    private sealed class LeafShape<T>() : ShapeOf<T>(EquivalencyNodeKind.Leaf);

    private sealed class SequenceShape<T, TElement>() : ShapeOf<T>(EquivalencyNodeKind.Sequence)
    {
        public override Type? ElementType => typeof(TElement);
    }

    private sealed class ReadOnlyMemorySequenceShape<TElement>() : ShapeOf<ReadOnlyMemory<TElement>>(EquivalencyNodeKind.Sequence)
    {
        public override Type? ElementType => typeof(TElement);
        public override IEnumerable GetElements(object instance) => ((ReadOnlyMemory<TElement>)instance).ToArray();
    }

    private sealed class OpaqueShape<T>() : ShapeOf<T>(EquivalencyNodeKind.Opaque);

    private sealed class SetShape<T, TElement>(bool keepsAnOrder) : ShapeOf<T>(EquivalencyNodeKind.Set)
    {
        public override bool KeepsAnOrder => keepsAnOrder;
        public override Type? ElementType => typeof(TElement);
    }

    private sealed class DictionaryShape<TKey, TValue>() : ShapeOf<Dictionary<TKey, TValue>>(EquivalencyNodeKind.Dictionary)
        where TKey : notnull
    {
        public override Type? KeyType => typeof(TKey);
        public override Type? ValueType => typeof(TValue);
        public override IEnumerable<KeyValuePair<object?, object?>> GetEntries(object instance) =>
            ((Dictionary<TKey, TValue>)instance).Select(entry => new KeyValuePair<object?, object?>(entry.Key, entry.Value));
    }

    private sealed class ComplexShape<T>(params EquivalencyMemberShape[] members) : ShapeOf<T>(EquivalencyNodeKind.Complex)
    {
        public override IReadOnlyList<EquivalencyMemberShape> Members => members;
        public override EquivalencyMemberShape? FindMember(string name) => members.FirstOrDefault(member => member.Name == name);
    }

    private sealed class Member<T, TMember>(string name, Func<T, TMember> get) : EquivalencyMemberShape
    {
        public override string Name => name;
        public override Type DeclaredType => typeof(TMember);
        public override object? GetValue(object instance) => get((T)instance);
    }
}
