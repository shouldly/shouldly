using Shouldly.Equivalency;

namespace Shouldly.Tests.InternalTests;

public class EquivalencyPathTests
{
    [Fact]
    public void WritesEachKindOfSegmentWithItsType()
    {
        var root = new EquivalencyPath(EquivalencyPath.Root.StepToItself(), typeof(object));
        var items = new EquivalencyPath(root.StepToMember("Items"), typeof(int[]));
        var element = new EquivalencyPath(items.StepToElement(3), null);
        var cell = new EquivalencyPath(element.StepToElement(new int[2, 3, 4], 14), null);
        var path = new EquivalencyPath(cell.StepToKey("key"), typeof(int));

        path.ToSegments().ShouldBe(
            [" [System.Object]", "Items [System.Int32[]]", "Element [3]", "Element [1,0,2]", "[\"key\"] [System.Int32]"]);
    }

    [Fact]
    public void KeepsTheFirstTypeWhenASegmentIsGivenAnother()
    {
        var first = new EquivalencyPath(EquivalencyPath.Root.StepToElement(0), typeof(string));
        var path = new EquivalencyPath(first.StepToItself(), typeof(int));

        path.ToSegments().ShouldBe(["Element [0] [System.String] [System.Int32]"]);
    }
}
