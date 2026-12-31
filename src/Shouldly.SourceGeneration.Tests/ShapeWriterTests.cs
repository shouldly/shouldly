using Shouldly.Equivalency;
using Shouldly.SourceGeneration.Model;
using Shouldly.SourceGeneration.Writing;

namespace Shouldly.SourceGeneration.Tests;

/// <summary>The C# written for each shape. No code is compiled here: what the writer is given says all it needs.</summary>
public class ShapeWriterTests
{
    private static readonly TypeReference.Named Order = new("global::Order");
    private static readonly TypeReference.Named Int = new("global::System.Int32");
    private static readonly TypeReference.Named String = new("global::System.String");
    private static readonly TypeReference.LookedUp Secret = new("Tests+Secret, Tests");
    private static readonly TypeExample AnonymousId = new TypeExample.AnonymousObject([new("Id", new TypeExample.DefaultOf("global::System.Int32"))]);

    [Fact]
    public void WritesALeaf() =>
        Write(new ShapeModel.Leaf("", "Money", new TypeReference.Named("global::Money"))).ShouldBeCode(
            """
            // Money
            Registry.AddLeaf(typeof(global::Money));
            """);

    [Fact]
    public void WritesHowToReadAUnion() =>
        Write(new ShapeModel.Union("", "Pet", new TypeReference.Named("global::Pet"),
            new MemberModel.Read("Value", new TypeReference.Named("global::Pet"), new TypeReference.Named("global::System.Object")))).ShouldBeCode(
            """
            // Pet
            Registry.AddUnion(typeof(global::Pet),
                new Member("Value", typeof(global::System.Object), static o => ((global::Pet)o).Value));
            """);

    [Fact]
    public void WritesAComplexTypeAndItsMembers() =>
        Write(new ShapeModel.Complex("", "Order", Order, ShapeTraits.None,
        [
            new MemberModel.Read("Id", Order, Int),
            new MemberModel.Read("Name", new TypeReference.Named("global::Base"), String)
        ])).ShouldBeCode(
            """
            // Order
            Registry.AddComplex(typeof(global::Order),
                Traits.None,
                new Member("Id", typeof(global::System.Int32), static o => ((global::Order)o).Id),
                new Member("Name", typeof(global::System.String), static o => ((global::Base)o).Name));
            """);

    [Fact]
    public void WritesASequence() =>
        Write(new ShapeModel.Sequence("", "Orders", new TypeReference.Named("global::Orders"), ShapeTraits.None, Order,
        [
            new MemberModel.Read("Total", new TypeReference.Named("global::Orders"), Int),
            new MemberModel.Read("Count", new TypeReference.Named("global::Orders"), Int, IsCompared: false)
        ])).ShouldBeCode(
            """
            // Orders
            Registry.AddSequence(typeof(global::Orders),
                Traits.None,
                typeof(global::Order),
                new Member("Total", typeof(global::System.Int32), static o => ((global::Orders)o).Total),
                new Member("Count", typeof(global::System.Int32), static o => ((global::Orders)o).Count, false));
            """);

    [Fact]
    public void WritesASetThatDoesNotSayWhatItHolds() =>
        Write(new ShapeModel.Set("", "Orders", new TypeReference.Named("global::Orders"), ShapeTraits.KeepsAnOrder, null, [])).ShouldBeCode(
            """
            // Orders
            Registry.AddSet(typeof(global::Orders),
                Traits.KeepsAnOrder,
                null);
            """);

    [Fact]
    public void WritesADictionary() =>
        Write(new ShapeModel.Dictionary("", "ByName", new TypeReference.Named("global::ByName"), ShapeTraits.None, String, Secret, null, [])).ShouldBeCode(
            """
            // ByName
            Registry.AddDictionary(typeof(global::ByName),
                Traits.None,
                typeof(global::System.String),
                global::System.Type.GetType("Tests+Secret, Tests", true),
                null);
            """);

    [Fact]
    public void WritesHowToReadTheEntriesOfADictionary() =>
        Write(new ShapeModel.Dictionary("", "ByName", new TypeReference.Named("global::ByName"), ShapeTraits.None, String, Int, new(String, Int), []))
            .ShouldContain("Registry.ReadEntries<global::System.String, global::System.Int32>);");

    [Fact]
    public void WritesEveryTrait() =>
        Write(new ShapeModel.Complex("", "Order", Order, ShapeTraits.DefinesEquality | ShapeTraits.IsRecord | ShapeTraits.KeepsAnOrder, []))
            .ShouldContain("Traits.DefinesEquality | Traits.IsRecord | Traits.KeepsAnOrder");

    // The writer writes the names of the generator's enum, which the generated code takes to be those of Shouldly's.
    [Fact]
    public void KnowsTheTraitsShouldlyDoes() =>
        Enum.GetNames<ShapeTraits>().ShouldBe(Enum.GetNames<EquivalencyShapeTraits>());

    [Fact]
    public void LooksUpWhatItCannotRead() =>
        Write(new ShapeModel.Complex("", "Tests.Secret", Secret, ShapeTraits.None,
        [
            new MemberModel.LookedUp("Id", Secret),
            new MemberModel.LookedUp("Name", Secret, IsField: true, IsCompared: false),
            new MemberModel.LookedUp("Hidden", Order)
        ])).ShouldBeCode(
            """
            // Tests.Secret
            Registry.AddComplex(global::System.Type.GetType("Tests+Secret, Tests", true),
                Traits.None,
                new Member(global::System.Type.GetType("Tests+Secret, Tests", true).GetProperty("Id", Declared)),
                new Member(global::System.Type.GetType("Tests+Secret, Tests", true).GetField("Name", Declared), false),
                new Member(typeof(global::Order).GetProperty("Hidden", Declared)));
            """);

    [Fact]
    public void WritesAMemberOfATypeItCannotReferToAsAnObject() =>
        Write(new ShapeModel.Complex("", "Order", Order, ShapeTraits.None, [new MemberModel.Read("Value", Order, null)]))
            .ShouldContain("new Member(\"Value\", typeof(object), static o => ((global::Order)o).Value)");

    [Fact]
    public void WritesAnAnonymousTypeAsAnExample()
    {
        var type = new TypeReference.ByExample(AnonymousId);
        Write(new ShapeModel.Complex("", "<anonymous type: int Id>", type, ShapeTraits.DefinesEquality, [new MemberModel.Read("Id", type, Int)])).ShouldBeCode(
            """
            // <anonymous type: int Id>
            Registry.AddComplex(TypeOf(static () => new { Id = default(global::System.Int32) }),
                Traits.DefinesEquality,
                new Member("Id", typeof(global::System.Int32), static o => As(o, static () => new { Id = default(global::System.Int32) }).Id));
            """);
    }

    [Fact]
    public void WritesAnEmptyAnonymousType() =>
        Write(new ShapeModel.Complex("", "", new TypeReference.ByExample(new TypeExample.AnonymousObject([])), ShapeTraits.None, []))
            .ShouldContain("TypeOf(static () => new { })");

    // An example of List<T>, for an anonymous T, needs a function to infer T with. Each shape declares the ones it calls.
    [Fact]
    public void WritesAFunctionForEachKindOfTypeThatHoldsAnAnonymousOne()
    {
        var list = new TypeExample.GenericOf("global::List", [new(AnonymousId)]);
        var type = new TypeReference.ByExample(new TypeExample.AnonymousObject(
        [
            new("List", list),
            new("SameKindOfList", list),
            new("Jagged", new TypeExample.ArrayOf(new TypeExample.ArrayOf(AnonymousId, 2), 1)),
            new("Pair", new TypeExample.GenericOf("global::Pair", [new(new TypeExample.DefaultOf("global::System.Int32")), new(AnonymousId, MustBeAClass: true)]))
        ]));

        var code = Write(new ShapeModel.Leaf("", "holder", type));

        const string id = "new { Id = default(global::System.Int32) }";
        code.ShouldBeCode(
            $$"""
              // holder
              Registry.AddLeaf(TypeOf(static () => new { List = Example0({{id}}), SameKindOfList = Example0({{id}}), Jagged = Example1(Example2({{id}})), Pair = Example3(default(global::System.Int32), {{id}}) }));
              static global::List<T0> Example0<T0>(T0 t0) => default;
              static T0[] Example1<T0>(T0 t0) => default;
              static T0[,] Example2<T0>(T0 t0) => default;
              static global::Pair<T0, T1> Example3<T0, T1>(T0 t0, T1 t1) where T1 : class => default;
              """);
    }

    [Fact]
    public void EscapesNames()
    {
        var code = Write(new ShapeModel.Complex("", "two\r\nlines", new TypeReference.LookedUp("""A\+B"C"""), ShapeTraits.None,
        [
            new MemberModel.Read("event", Order, Int),
            new MemberModel.Read("record", new TypeReference.ByExample(new TypeExample.AnonymousObject([new("record", new TypeExample.DefaultOf("int"))])), Int)
        ]));

        code.ShouldContain("// two  lines\n");
        code.ShouldContain("""GetType("A\\+B\"C", true)""");
        code.ShouldContain("""new Member("event", typeof(global::System.Int32), static o => ((global::Order)o).@event)""");
        code.ShouldContain("new { @record = default(int) }).@record");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SuppressesTrimmingWarningsOnlyWhereAMemberGivesThem(bool isUntrimmable) =>
        ShapeWriter.Write([new ShapeModel.Complex("", "Order", Order, ShapeTraits.None, [new MemberModel.Read("Id", Order, Int, IsUntrimmable: isUntrimmable)])])
            .Contains("UnconditionalSuppressMessage(\"Trimming\", \"IL2026\")").ShouldBe(isUntrimmable);

    [Fact]
    public void RegistersEveryShapeWhenTheAssemblyIsLoaded()
    {
        var code = ShapeWriter.Write([new ShapeModel.Leaf("a", "A", Order), new ShapeModel.Leaf("b", "B", Int)]);

        code.ShouldStartWith("// <auto-generated/>\n");
        code.ShouldContain(
            """
                    [global::System.Runtime.CompilerServices.ModuleInitializer]
                    internal static void Register()
                    {
                        TryRegister(Shape0);
                        TryRegister(Shape1);
                    }

            """.ReplaceLineEndings("\n"));
        code.ShouldContain("[global::System.CodeDom.Compiler.GeneratedCode(\"Shouldly.SourceGeneration\", \"");
        code.ShouldNotContain("\r");
    }

    /// <summary>The body of the method written for a shape.</summary>
    private static string Write(ShapeModel shape)
    {
        const string start = "private static void Shape0()\n        {\n";
        const string end = "\n        }\n    }\n}\n";

        var code = ShapeWriter.Write([shape]);
        code.ShouldEndWith(end);
        var body = code[(code.IndexOf(start, StringComparison.Ordinal) + start.Length)..^end.Length];
        return string.Join("\n", body.Split('\n').Select(line => line[12..]));
    }
}
