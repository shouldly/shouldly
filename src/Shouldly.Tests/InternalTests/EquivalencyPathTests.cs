using Shouldly.Equivalency;

namespace Shouldly.Tests.InternalTests;

public class EquivalencyPathTests
{
    [Fact]
    public void WritesEachKindOfSegmentWithItsType()
    {
        var path = EquivalencyPath.Root
            .AnnotateWith(typeof(object), null)
            .Append("Items")
            .AnnotateWith(typeof(int[]), null)
            .AppendElement(3)
            .AppendKey("key")
            .AnnotateWith(typeof(int), typeof(object));

        path.ToSegments().ShouldBe([" [System.Object]", "Items [System.Int32[]]", "Element [3]", "[\"key\"] [System.Int32]"]);
    }

    [Fact]
    public void KeepsTheFirstTypeWhenASegmentIsGivenAnother()
    {
        var path = EquivalencyPath.Root
            .AppendElement(0)
            .AnnotateWith(typeof(string), null)
            .AnnotateWith(typeof(int), null);

        path.ToSegments().ShouldBe(["Element [0] [System.String] [System.Int32]"]);
    }

    [Fact]
    public void NamesTheDeclaredTypeInPlaceOfAnInternalOneOfDotNet()
    {
        var path = EquivalencyPath.Root
            .Append("Type")
            .AnnotateWith(typeof(string).GetType(), typeof(Type));

        path.ToSegments().ShouldBe(["Type [System.Type]"]);
    }
}
