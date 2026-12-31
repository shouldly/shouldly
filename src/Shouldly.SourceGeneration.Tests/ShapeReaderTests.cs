using Microsoft.CodeAnalysis;
using Shouldly.SourceGeneration.Model;
using Shouldly.SourceGeneration.Reading;

namespace Shouldly.SourceGeneration.Tests;

/// <summary>
/// What the generator makes of a type, before any code is written. ShapeParityTests compares the outcome with
/// reflection, for many more types. These tests are of the decisions reflection doesn't have to make: how generated code
/// can refer to a type, and read its members.
/// </summary>
public class ShapeReaderTests
{
    private static readonly TypeReference.Named Int = new("global::System.Int32");

    [Fact]
    public void ReadsAMemberFromTheTypeThatDeclaresIt() =>
        MembersOf("public class Base { public int Id { get; set; } } public class Order : Base { public int Quantity; }", "Order").ShouldBe(
        [
            new MemberModel.Read("Quantity", new TypeReference.Named("global::Order"), Int),
            new MemberModel.Read("Id", new TypeReference.Named("global::Base"), Int)
        ]);

    [Fact]
    public void LooksUpAMemberThatCannotBeRead()
    {
        var order = new TypeReference.Named("global::Order");
        MembersOf(
            """
            public unsafe class Order
            {
                public int PrivateGetter { private get; set; }
                public int InternalGetter { internal get; set; }
                [Obsolete("", true)] public int Obsolete;
                public int* Pointer { get; set; }
            }
            """, "Order").ShouldBe(
        [
            new MemberModel.LookedUp("Obsolete", order, IsField: true),
            new MemberModel.LookedUp("PrivateGetter", order),
            new MemberModel.Read("InternalGetter", order, Int),
            new MemberModel.LookedUp("Pointer", order)
        ]);
    }

    [Fact]
    public void LooksUpAPrivateType()
    {
        var secret = new TypeReference.LookedUp("Tests+Secret, Tests");
        var shape = Read("public class Tests { private class Secret { public int Id { get; set; } } }", "Tests+Secret").Shape.ShouldNotBeNull();

        shape.Type.ShouldBe(secret);
        shape.Members.ShouldBe([new MemberModel.LookedUp("Id", secret)]);
    }

    // A tuple of a private type isn't private itself, but generated code can't name it any more than the type.
    [Fact]
    public void LooksUpATupleOfAPrivateType()
    {
        var shape = ReadValue("public class Tests { private class Secret; object Value() => (1, new Secret()); }").Shape.ShouldNotBeNull();

        var type = shape.Type.ShouldBeOfType<TypeReference.LookedUp>();
        type.MetadataName.ShouldStartWith("System.ValueTuple`2[[System.Int32, ");
        type.MetadataName.ShouldContain("[Tests+Secret, Tests]");
        shape.Members.ShouldBe([new MemberModel.LookedUp("Item1", type, IsField: true), new MemberModel.LookedUp("Item2", type, IsField: true)]);
    }

    [Fact]
    public void ReadsATupleByTheNamesItHasAtRunTime()
    {
        var shape = ReadValue("public class Tests { object Value() => (Id: 1, 2, 3, 4, 5, 6, 7, Eighth: 8); }").Shape.ShouldNotBeNull();
        shape.Members.Select(member => member.Name).ShouldBe(["Item1", "Item2", "Item3", "Item4", "Item5", "Item6", "Item7", "Rest"]);
    }

    [Fact]
    public void WritesAnExampleOfAnAnonymousType()
    {
        var shape = ReadValue("public class Tests { object Value() => new { Id = 1, Items = new[] { new { Name = \"\" } } }; }").Shape.ShouldNotBeNull();

        var type = new TypeReference.ByExample(new TypeExample.AnonymousObject(
        [
            new("Id", new TypeExample.DefaultOf("global::System.Int32")),
            new("Items", new TypeExample.ArrayOf(new TypeExample.AnonymousObject([new("Name", new TypeExample.DefaultOf("global::System.String"))]), 1))
        ]));
        shape.Type.ShouldBe(type);
        shape.Members[0].ShouldBe(new MemberModel.Read("Id", type, Int));
    }

    [Fact]
    public void WritesAnExampleOfATypeThatHoldsAnAnonymousOne()
    {
        var shape = ReadValue(
            """
            public class Holder<T, U> where T : class;
            public class Tests { static Holder<T, U> Hold<T, U>(T t, U u) where T : class => new(); object Value() => Hold(new { Id = 1 }, 2); }
            """).Shape.ShouldNotBeNull();

        shape.Type.ShouldBe(new TypeReference.ByExample(new TypeExample.GenericOf("global::Holder",
        [
            new(new TypeExample.AnonymousObject([new("Id", new TypeExample.DefaultOf("global::System.Int32"))]), MustBeAClass: true),
            new(new TypeExample.DefaultOf("global::System.Int32"))
        ])));
    }

    [Theory]
    [InlineData("new { Value = new Secret() }", "it holds a type that generated code can't name")]
    [InlineData("new { Value = (1, new Secret()) }", "it holds a type that generated code can't name")]
    [InlineData("new Entries<Secret>()", "its keys or values are of a type that generated code can't name")]
    [InlineData("Hold(new { Id = 1 })", "it holds an anonymous type, and generated code can't read its member 'Hidden'")]
    public void SaysWhyATypeCannotHaveAShape(string value, string problem)
    {
        var read = ReadValue(
            $$"""
              public class Holder<T> { public T Value { get; set; } public int Hidden { private get; set; } }
              public class Tests
              {
                  private class Secret;
                  private class Entries<T> : IReadOnlyDictionary<string, T>
                  {
                      public T this[string key] => default;
                      public IEnumerable<string> Keys => null;
                      public IEnumerable<T> Values => null;
                      public int Count => 0;
                      public bool ContainsKey(string key) => false;
                      public bool TryGetValue(string key, out T value) { value = default; return false; }
                      public IEnumerator<KeyValuePair<string, T>> GetEnumerator() => null;
                      System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => null;
                  }
                  static Holder<T> Hold<T>(T value) => new() { Value = value };
                  object Value() => {{value}};
              }
              """);

        read.Shape.ShouldBeNull();
        read.Problem.ShouldNotBeNull().ShouldStartWith(problem);
    }

    [Fact]
    public void ReadsAUnionByWhatItHolds()
    {
        const string code =
            """
            public class Dog; public class Cat;
            [System.Runtime.CompilerServices.Union]
            public class Pet
            {
                public Pet(Dog dog) { }
                public Pet(in Cat cat) { }
                public Pet(string name, int age) { }
                private Pet(int id) { }
                public object Value => null;
                public int Other => 1;
            }
            """;

        var pet = Read(code, "Pet");
        var type = new TypeReference.Named("global::Pet");
        pet.Shape.ShouldBeOfType<ShapeModel.Union>().Value.ShouldBe(new MemberModel.Read("Value", type, new TypeReference.Named("global::System.Object")));
        pet.Reaches.Select(reached => reached.Name).ShouldBe(["Dog", "Cat"]);
    }

    [Fact]
    public void ReadsAUnionByTheMembersItNests()
    {
        const string code =
            """
            public class Dog; public class Cat;
            public interface IPet { static Pet Create(Cat cat) => null; object Value { get; } }
            [System.Runtime.CompilerServices.Union]
            public class Pet : Pet.IUnionMembers
            {
                public Pet(int notACase) { }
                public object Value => null;
                object IPet.Value => null;
                public interface IUnionMembers : IPet { static Pet Create(Dog dog) => null; }
            }
            """;

        var pet = Read(code, "Pet");
        pet.Shape.ShouldBeOfType<ShapeModel.Union>().Value.ShouldBeOfType<MemberModel.Read>()
            .ReadFrom.ShouldBe(new TypeReference.Named("global::IPet"));
        pet.Reaches.Select(reached => reached.Name).ShouldBe(["Dog", "Cat"]);
    }

    [Fact]
    public void KnowsWhichKindOfCollectionATypeIs()
    {
        const string code =
            """
            public class Numbers : List<int> { public int Total { get; set; } }
            public class Names : SortedSet<string>;
            public class ByName : Dictionary<string, int>;
            """;

        var numbers = Read(code, "Numbers").Shape.ShouldBeOfType<ShapeModel.Sequence>();
        numbers.ItemType.ShouldBe(Int);
        numbers.Members.Where(member => member.IsCompared).Select(member => member.Name).ShouldBe(["Total"]);

        Read(code, "Names").Shape.ShouldBeOfType<ShapeModel.Set>().Traits.ShouldBe(ShapeTraits.KeepsAnOrder);

        var byName = Read(code, "ByName").Shape.ShouldBeOfType<ShapeModel.Dictionary>();
        byName.ValueType.ShouldBe(Int);
        byName.Entries.ShouldBeNull();
    }

    [Theory]
    [InlineData("System.Int32")]
    [InlineData("System.DayOfWeek")]
    [InlineData("System.Text.StringBuilder")]
    [InlineData("Microsoft.Win32.SafeHandles.SafeWaitHandle")]
    [InlineData("System.IDisposable")]
    public void NeedsNoShapeForWhatShouldlyKnowsOrNoValueIsOf(string type)
    {
        var read = Read("", type);
        read.Shape.ShouldBeNull();
        read.Problem.ShouldBeNull();
    }

    private static EquatableArray<MemberModel> MembersOf(string code, string type) =>
        Read(code, type).Shape.ShouldNotBeNull().Members;

    private static ReadType Read(string code, string type)
    {
        var compilation = TestCompilation.Compile(code);
        return ShapeReader.For(compilation).Read(compilation.GetTypeByMetadataName(type).ShouldNotBeNull());
    }

    /// <summary>Reads the type of what the code's method Value returns, which may have no name to find it by.</summary>
    private static ReadType ReadValue(string code)
    {
        var compilation = TestCompilation.Compile(code);
        var tree = compilation.SyntaxTrees.Single();
        var value = tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax>()
            .Single(method => method.Identifier.ValueText == "Value")
            .ExpressionBody!.Expression;
        return ShapeReader.For(compilation).Read(
            (INamedTypeSymbol)compilation.GetSemanticModel(tree).GetTypeInfo(value, TestContext.Current.CancellationToken).Type!);
    }
}
