using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Net;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using System.Xml;
using Microsoft.CodeAnalysis;
using Shouldly.Equivalency;
using Shouldly.SourceGeneration.Reading;
using Shouldly.Tests.ShouldBeEquivalentTo;

// Named and placed as .NET's own groupings are.
namespace System.Linq
{
    public class UnknownGrouping : List<int>, IGrouping<int, int>
    {
        public int Key => 1;
        public int Extra { get; set; }
    }
}

namespace Shouldly.SourceGeneration.Tests
{
    /// <summary>
    /// The generator says of a type's symbol what ReflectionShapeProvider says of the type. These tests compare the two, for
    /// every type this project's scenarios use and the ones in AwkwardTypes.
    /// </summary>
    public class ShapeParityTests
    {
        [Fact]
        public void ThisProjectRunsWithoutReflection() =>
            EquivalencyShapes.IsReflectionEnabledByDefault.ShouldBeFalse();

        [Fact]
        public void EveryGeneratedShapeSaysWhatReflectionDoes()
        {
            var shapes = RegisteredShapeProvider.Instance.RegisteredShapes;
            shapes.Count.ShouldBeGreaterThan(150);

            var differences = shapes
                .Where(shape => !shape.Type.IsInterface && !shape.Type.IsAbstract)
                .Select(shape => (shape.Type, Generated: Describe(shape), Reflected: Describe(ReflectionShapeProvider.Instance.GetShape(shape.Type))))
                .Where(pair => pair.Generated != pair.Reflected)
                .Select(pair => $"{pair.Type}\n  generated: {pair.Generated}\n  reflected: {pair.Reflected}");

            string.Join("\n", differences).ShouldBeEmpty();
        }

        // .NET's collections and values that turn up where no type said they would, such as in an object-typed member.
        [Fact]
        public void EveryShapeKnownWithoutGeneratingItSaysWhatReflectionDoes()
        {
            object[] values =
            [
                1, 1.5m, "a", 'a', DayOfWeek.Friday, Guid.Empty, DateTime.MinValue, DateOnly.MinValue, TimeSpan.Zero, new Uri("https://a.b"),
                new Version(1, 2), typeof(int), new Action(() => { }), JsonNode.Parse("[1]")!, new object(), new StringBuilder(), Stream.Null, new XmlDocument(),
                DateTimeOffset.MinValue, TimeOnly.MinValue, BigInteger.One, Half.One, Int128.One, UInt128.One, new Index(1), new Range(1, 2),
                CultureInfo.InvariantCulture, IPAddress.Loopback, new IPEndPoint(IPAddress.Loopback, 80), new DnsEndPoint("example.test", 80),
                new long[1], new long[1, 1], new long[1][], new Queue<long>(), new Stack<long>(), new LinkedList<long>(), new ArrayList(),
                new HashSet<long>(), new SortedSet<long>(), new Dictionary<long, long>(), new SortedDictionary<long, long>(), new SortedList<long, long>(),
                new OrderedDictionary<long, long>(), new Hashtable(), new SortedList(), new OrderedDictionary(), new ConcurrentDictionary<long, long>(),
                new ConcurrentBag<long>(), new ReadOnlyDictionary<long, long>(new Dictionary<long, long>()), new ReadOnlyCollection<long>([]),
                ImmutableArray<long>.Empty, ImmutableList<long>.Empty, ImmutableHashSet<long>.Empty, ImmutableSortedSet<long>.Empty,
                ImmutableDictionary<long, long>.Empty, ImmutableSortedDictionary<long, long>.Empty,
                new[] { 1L }.ToFrozenSet(), new Dictionary<long, long> { [1] = 1 }.ToFrozenDictionary(), new Dictionary<long, long>().Keys,
                new Memory<long>(), new ReadOnlyMemory<long>(), new BitArray(1), new NameValueCollection(), new WebHeaderCollection(),
                System.Web.HttpUtility.ParseQueryString(""), new StringDictionary(), new DictionaryEntry(),
                Enumerable.Range(1, 3).Where(i => i > 1), Enumerable.Range(1, 3).Select(i => (long)i), Iterate(), CollectionExpression()
            ];

            var differences = values
                .Select(value => value.GetType())
                .Select(type => (
                    Type: type,
                    Known: RegisteredShapeProvider.Instance.GetShape(type) is { } shape ? Describe(shape, withMembers: false) : "none",
                    Reflected: Describe(ReflectionShapeProvider.Instance.GetShape(type), withMembers: false)))
                .Where(pair => pair.Known != pair.Reflected)
                .Select(pair => $"{pair.Type}\n  known:     {pair.Known}\n  reflected: {pair.Reflected}");

            string.Join("\n", differences).ShouldBeEmpty();

            static IEnumerable<long> Iterate()
            {
                yield return 1;
            }

            static IEnumerable<long> CollectionExpression() => [1, 2];
        }

        // The generator writes no shape for a type it takes to be built in, so Shouldly has to take it to be too.
        [Fact]
        public void TheGeneratorAndShouldlyAgreeOnWhichTypesAreBuiltIn()
        {
            var compilation = TestCompilation.Compile("");
            var types = compilation.References
                .Select(compilation.GetAssemblyOrModuleSymbol)
                .OfType<IAssemblySymbol>()
                .Where(assembly => assembly.Name.StartsWith("System.", StringComparison.Ordinal))
                .SelectMany(assembly => Assembly.Load(assembly.Name).GetExportedTypes()
                    .Select(type => (Type: type, Symbol: assembly.GetTypeByMetadataName(type.FullName!))))
                .Where(pair => pair.Symbol is not null)
                .ToList();
            types.Count.ShouldBeGreaterThan(1000);

            types
                .Where(pair => TypeTraits.IsBuiltInLeaf(pair.Symbol!) != FrameworkTypes.IsBuiltInLeaf(pair.Type))
                .Select(pair => pair.Type.FullName)
                .ShouldBeEmpty();

            // The generator does write a shape for the other values that Shouldly knows, and it has to be a value's.
            types
                .Where(pair => RegisteredShapeProvider.Instance.GetShape(pair.Type)?.Kind == EquivalencyNodeKind.Leaf)
                .Where(pair => TypeTraits.KindOf(pair.Symbol!, TypeTraits.DefinesEquality(pair.Symbol!, compilation)) != NodeKind.Leaf)
                .Select(pair => pair.Type.FullName)
                .ShouldBeEmpty();
        }

        [Fact]
        public void ReadsPrivateTypesAsReflectionDoes()
        {
            foreach (var value in HoldsPrivateTypes.Values)
            {
                var generated = RegisteredShapeProvider.Instance.GetShape(value.GetType()).ShouldNotBeNull($"{value.GetType()}");
                var reflected = ReflectionShapeProvider.Instance.GetShape(value.GetType());

                generated.Members.Select(member => member.GetValue(value)).ShouldBe(reflected.Members.Select(member => member.GetValue(value)));
            }
        }

        [Fact]
        public void ReadsEveryKindOfMember()
        {
            var value = new Derived { BaseField = 1, DerivedField = 2, Overridden = "3", Shadowed = 4, ShadowedByAField = 5 };
            var generated = RegisteredShapeProvider.Instance.GetShape(typeof(Derived)).ShouldNotBeNull();
            generated.Members.ToDictionary(member => member.Name, member => member.GetValue(value)).ShouldBe(new Dictionary<string, object?>
            {
                ["DerivedField"] = 2,
                ["ShadowedByAField"] = 5,
                ["BaseField"] = 1,
                ["Overridden"] = "3",
                ["Shadowed"] = 4,
                ["ShadowedByAMethod"] = 1
            });

            var accessors = RegisteredShapeProvider.Instance.GetShape(typeof(Accessors)).ShouldNotBeNull();
            accessors.FindMember("PrivateGetter")!.GetValue(new Accessors { PrivateGetter = 6 }).ShouldBe(6);
            accessors.FindMember("Pointer").ShouldNotBeNull();
            accessors.FindMember("Span").ShouldBeNull();
        }

        [Fact]
        public void ComparesTheEntriesOfADictionaryThatIsNotAnIDictionary()
        {
            new WrittenDictionary().ShouldBeEquivalentTo(new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 });
            Should.Throw<ShouldAssertException>(() => new WrittenDictionary().ShouldBeEquivalentTo(new Dictionary<string, int> { ["b"] = 2, ["a"] = 3 }))
                .Message.ShouldContain("[\"a\"]");
        }

        [Fact]
        public void ComparesAnonymousTypesHoldingCollectionsOfAnonymousTypes()
        {
            object Actual(int id) => new
            {
                Name = "a",
                List = new[] { new { Id = id, Tags = new[] { "x" } } }.ToList(),
                Array = new[] { new { Id = id } },
                ByName = new[] { new { Id = id } }.ToDictionary(item => "k" + item.Id),
                Pair = KeyValuePair.Create("k", new { Id = id }),
                Tuple = (new { Id = id }, 1)
            };

            // The same anonymous type as the helper's, which the call can't see into.
            var expected = new
            {
                Name = "a",
                List = new[] { new { Id = 1, Tags = new[] { "x" } } }.ToList(),
                Array = new[] { new { Id = 1 } },
                ByName = new[] { new { Id = 1 } }.ToDictionary(item => "k" + item.Id),
                Pair = KeyValuePair.Create("k", new { Id = 1 }),
                Tuple = (new { Id = 1 }, 1)
            };

            Actual(1).ShouldBeEquivalentTo(expected);
            var message = Should.Throw<ShouldAssertException>(() => Actual(2).ShouldBeEquivalentTo(expected)).Message;
            message.ShouldContain("List");
            message.ShouldContain("Pair");
            message.ShouldContain("Item1");
        }

        [Fact]
        public void ComparesGroupings()
        {
            var words = new[] { "apple", "avocado", "banana" };
            words.GroupBy(word => word[0]).ShouldBeEquivalentTo(words.GroupBy(word => word[0]));
            Should.Throw<ShouldAssertException>(() =>
                    words.GroupBy(word => word[0]).ShouldBeEquivalentTo(words.GroupBy(word => char.ToUpperInvariant(word[0]))))
                .Message.ShouldContain("Key");
        }

        [Fact]
        public void FindsTheMembersOfFrameworkCollections()
        {
            new { Items = new List<int> { 1, 2 }, Array = new[] { 1, 2, 3 } }
                .ShouldBeEquivalentTo(new { Items = new { Count = 2 }, Array = new { Length = 3 } });
            Should.Throw<ShouldAssertException>(() =>
                new { Items = new List<int> { 1, 2 } }.ShouldBeEquivalentTo(new { Items = new { Count = 3 } }));
        }

        [Fact]
        public void ThrowsForATypeNothingSaidWouldTurnUp()
        {
            var exception = Should.Throw<NotSupportedException>(() => Compare(new NeverMentioned()));
            exception.Message.ShouldContain("ShapeParityTests+NeverMentioned");
            exception.Message.ShouldContain("[GenerateEquivalencyShape]");

            static void Compare(object value) => value.ShouldBeEquivalentTo(Activator.CreateInstance(value.GetType()));
        }

        // The key's ToString never ends, so the exception can't say where the value is by writing the key out.
        [Fact]
        public void ThrowsForATypeNothingSaidWouldTurnUpUnderAKeyThatCannotBeWrittenOut()
        {
            var exception = Should.Throw<NotSupportedException>(() => Create().ShouldBeEquivalentTo(Create()));
            exception.Message.ShouldContain("ShapeParityTests+NeverMentioned");
            exception.Message.ShouldContain(nameof(DeepNestingScenario.EndlessRecord));

            static Dictionary<DeepNestingScenario.EndlessRecord, object> Create() => new() { [new(1)] = NeverMentioned.Create() };
        }

        [Fact]
        public void ThrowsForACollectionNothingSaidWouldTurnUp()
        {
            // Whether its order is compared can't be told, whichever side it is on.
            Should.Throw<NotSupportedException>(() => Set().ShouldBeEquivalentTo(new[] { 1, 2 })).Message.ShouldContain("+NeverMentionedSet");
            Should.Throw<NotSupportedException>(() => new[] { 1, 2 }.ShouldBeEquivalentTo(Set())).Message.ShouldContain("+NeverMentionedSet");
            Should.Throw<NotSupportedException>(() => Grouping(1).ShouldBeEquivalentTo(Grouping(2))).Message.ShouldContain("UnknownGrouping");

            static IEnumerable<int> Set() => new NeverMentionedSet { 1, 2 };
            static IGrouping<int, int> Grouping(int extra) => new UnknownGrouping { Extra = extra };
        }

        [Fact]
        public void SaysThatAValueIsNoCollectionWithoutKnowingItsType() =>
            Should.Throw<ShouldAssertException>(() => ((object)NeverMentioned.Create()).ShouldBeEquivalentTo(new[] { 1 }));

        [Fact]
        public void SaysThatAnObjectHasNoSuchMember() =>
            Should.Throw<ShouldAssertException>(() => new object().ShouldBeEquivalentTo(new { Id = 1 })).Message.ShouldContain("Id");

        [Fact]
        public void ComparesTheItemsOfMemory()
        {
            Items(1).ShouldBeEquivalentTo(Items(1));
            Should.Throw<ShouldAssertException>(() => Items(1).ShouldBeEquivalentTo(Items(2))).Message.ShouldContain("Id");

            static ReadOnlyMemory<HeldInMemory> Items(int id) => new[] { new HeldInMemory { Id = id } };
        }

        [Fact]
        public void ReadsATypeThatRefersToEverDeeperTypes() =>
            new Endless<int> { Value = 1, Next = new() { Value = [2] } }
                .ShouldBeEquivalentTo(new Endless<int> { Value = 1, Next = new() { Value = [2] } });

        private class NeverMentioned
        {
            public int Id { get; set; }
            public static object Create() => new NeverMentioned();
        }

        private class NeverMentionedSet : HashSet<int>;

        private class HeldInMemory
        {
            public int Id { get; set; }
        }

        private static string Describe(EquivalencyTypeShape shape) => Describe(shape, withMembers: true);

        private static string Describe(EquivalencyTypeShape shape, bool withMembers)
        {
            var text = $"{shape.Kind} order:{shape.KeepsAnOrder} equality:{shape.DefinesEquality} record:{shape.IsRecord}";
            // Equality is only asked about for a type compared by its members.
            if (shape.Kind != EquivalencyNodeKind.Complex)
                text = $"{shape.Kind} order:{shape.KeepsAnOrder}";
            text += $" of {shape.ElementType} {shape.KeyType} {shape.ValueType}";
            if (!withMembers)
                return text;

            // Reflection says of a property that returns by reference that its type is a reference. Its value isn't.
            var members = shape.Members.Select(member => $"{(member.DeclaredType.IsByRef ? member.DeclaredType.GetElementType() : member.DeclaredType)} {member.Name}");

            // The assemblies a project compiles against list the members of .NET's types by name, and reflection as they were
            // written. So a failure can list the differences of two exceptions, say, in another order.
            if (FrameworkTypes.ShipsWithDotNet(shape.Type))
                members = members.Order(StringComparer.Ordinal);
            return text + " {" + string.Join(", ", members) + "}";
        }
    }
}
