using Shouldly.Equivalency.SourceGeneration.Model;

namespace Shouldly.Equivalency.SourceGeneration.Tests;

public class ModelTests
{
    private static readonly TypeReference Type = new TypeReference.Named("global::A");
    private static readonly LocationInfo Location = new("Tests.cs", new(1, 2), new(new(0, 1), new(0, 3)));

    [Fact]
    public void AnArrayEqualsAnotherWithEqualItems()
    {
        EquatableArray<string> array = ["a", "b"];

        array.ShouldBe(["a", "b"]);
        array.Equals(["a", "b"]).ShouldBeTrue();
        array.GetHashCode().ShouldBe(((EquatableArray<string>)["a", "b"]).GetHashCode());
        array.Equals(["b", "a"]).ShouldBeFalse();
        array.Equals(["a"]).ShouldBeFalse();
        ((EquatableArray<string>)[]).Equals(default).ShouldBeTrue();
    }

    [Fact]
    public void AnArrayCanHoldNull()
    {
        EquatableArray<string> array = ["a", null!];

        array.Equals(["a", null!]).ShouldBeTrue();
        array.Equals([null!, "a"]).ShouldBeFalse();
        array.GetHashCode().ShouldBe(((EquatableArray<string>)["a", null!]).GetHashCode());
    }

    [Fact]
    public void ShapesEqualOthersThatSayTheSame()
    {
        Shape("A", "Id").ShouldBe(Shape("A", "Id"));
        Shape("A", "Id").ShouldNotBe(Shape("A", "Name"));

        static ShapeModel Shape(string key, string member) =>
            new ShapeModel.Complex(key, key, Type, ShapeTraits.None,
            [
                new MemberModel.Read(member, new TypeReference.ByExample(new TypeExample.AnonymousObject([new(member, new TypeExample.DefaultOf("int"))])), Type)
            ]);
    }

    [Fact]
    public void ATypeIsGeneratedOnceInAnOrderThatDoesNotDependOnTheRequests()
    {
        ShapeModel a = new ShapeModel.Leaf("A", "A", Type), b = new ShapeModel.Leaf("B", "B", Type), c = new ShapeModel.Leaf("C", "C", Type);
        ShapeRequest one = new([b, a], []), other = new([c, b], []);

        ShapeRequest.ShapesOf([one, other]).ShouldBe([a, b, c]);
        ShapeRequest.ShapesOf([other, one]).ShouldBe([a, b, c]);
        ShapeRequest.ShapesOf([]).ShouldBeEmpty();
    }

    [Fact]
    public void AProblemIsReportedOnce()
    {
        var problem = new Problem("A", "reason", Location);
        var elsewhere = new Problem("A", "reason", Location with { FilePath = "Other.cs" });

        ShapeRequest.ProblemsOf([new([], [problem]), new([], [problem with { }, elsewhere])]).ShouldBe([problem, elsewhere]);
    }

    [Fact]
    public void AProblemBecomesADiagnosticWhereItWas()
    {
        var compilation = TestCompilation.Compile("");
        var diagnostic = new Problem("A", "reason", Location with { FilePath = "" }).ToDiagnostic(compilation);

        diagnostic.GetMessage().ShouldBe("No equivalency shape can be generated for 'A': reason");
        diagnostic.Location.SourceTree.ShouldBeSameAs(compilation.SyntaxTrees.Single());
        diagnostic.Location.SourceSpan.ShouldBe(Location.Span);

        // Only the location's file is known when the compilation no longer has it.
        new Problem("A", "reason", Location).ToDiagnostic(compilation).Location.GetLineSpan().Path.ShouldBe("Tests.cs");
    }
}
