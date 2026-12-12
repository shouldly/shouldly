namespace Shouldly.Tests.ShouldBe.EnumerableType;

public class MultiDimensionalArrayScenario
{
    [Fact]
    public void MultiDimensionalArrayScenarioShouldFail()
    {
        // TODO Multidimensional arrays are not outputted correctly?
        Verify.ShouldFail(() =>
            new[,] { { "1", "2" }, { "3", "5" } }.ShouldBe(new[,] { { "1", "2" }, { "3", "4" } }, "Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        new[,] { { "1", "2" }, { "3", "4" } }.ShouldBe(new[,] { { "1", "2" }, { "3", "4" } });
        ((object)new int[2, 2] { { 1, 2 }, { 3, 4 } }).ShouldBe(new long[2, 2] { { 1L, 2L }, { 3L, 4L } });
        new int[0, 3].ShouldBe(new int[0, 3]);
        new int[2, 1, 2] { { { 1, 2 } }, { { 3, 4 } } }.ShouldBe(new int[2, 1, 2] { { { 1, 2 } }, { { 3, 4 } } });
    }

    [Fact]
    public void DifferentDimensionsWithSameFlatElementsAreNotEqual()
    {
        var twoByThree = new int[2, 3] { { 1, 2, 3 }, { 4, 5, 6 } };
        var threeByTwo = new int[3, 2] { { 1, 2 }, { 3, 4 }, { 5, 6 } };

        twoByThree.ShouldNotBe(threeByTwo);
        ((object)twoByThree).ShouldNotBe(threeByTwo);
        Should.Throw<ShouldAssertException>(() => twoByThree.ShouldBe(threeByTwo))
            .Message.ShouldContain("their array dimensions differ (expected [3, 2], actual [2, 3])");
        Should.Throw<ShouldAssertException>(() => ((object)twoByThree).ShouldBe(threeByTwo));

        new int[0, 3].ShouldNotBe(new int[3, 0]);
        ((object)new int[0, 3]).ShouldNotBe(Array.Empty<int>());
    }

    [Fact]
    public void MultidimensionalArrayDoesNotFlattenAgainstOneDimensionalArrayOrCollection()
    {
        var twoByTwo = new int[2, 2] { { 1, 2 }, { 3, 4 } };
        var flat = new[] { 1, 2, 3, 4 };
        var threeD = new int[2, 2, 1] { { { 1 }, { 2 } }, { { 3 }, { 4 } } };

        ((object)twoByTwo).ShouldNotBe(flat);
        ((object)flat).ShouldNotBe(twoByTwo);
        ((object)twoByTwo).ShouldNotBe(threeD);
        ((object)twoByTwo).ShouldNotBe(new List<int> { 1, 2, 3, 4 });
        ((object)new List<int> { 1, 2, 3, 4 }).ShouldNotBe(twoByTwo);
        ((object)twoByTwo).ShouldNotBe(new HashSet<int> { 1, 2, 3, 4 });

        Should.Throw<ShouldAssertException>(() => ((object)twoByTwo).ShouldBe(flat))
            .Message.ShouldContain("their array dimensions differ (expected [4], actual [2, 2])");
        Should.Throw<ShouldAssertException>(() => ((object)twoByTwo).ShouldBe(new List<int> { 1, 2, 3, 4 }));

        new object[] { twoByTwo }.ShouldNotContain(flat);
        new List<int[,]> { new int[2, 3] { { 1, 2, 3 }, { 4, 5, 6 } } }
            .ShouldNotBe([new int[3, 2] { { 1, 2 }, { 3, 4 }, { 5, 6 } }]);
    }
}