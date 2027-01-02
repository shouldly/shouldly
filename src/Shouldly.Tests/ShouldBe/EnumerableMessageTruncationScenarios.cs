using Shouldly.Tests.TestHelpers;

namespace Shouldly.Tests.ShouldBe;

public class EnumerableMessageTruncationScenarios
{
    [Fact]
    public void NestedCollectionsShareASingleItemBudget()
    {
        var actual = Enumerable.Range(0, 300)
            .Select(r => Enumerable.Range(0, 300).Select(c => r * 300 + c).ToList())
            .ToList();
        var expected = Enumerable.Range(0, 300)
            .Select(r => Enumerable.Range(0, 300).Select(c => r * 300 + c).ToList())
            .ToList();
        expected[299][299] = -1;

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        message.ShouldContain("...");
        message.ShouldContain("first difference at index 299");
        message.Length.ShouldBeLessThan(20_000);
    }

    [Fact]
    public void NestedCollectionsWithDifferenceInFirstRowStayBounded()
    {
        var actual = Enumerable.Range(0, 300)
            .Select(r => Enumerable.Range(0, 300).Select(c => r * 300 + c).ToList())
            .ToList();
        var expected = Enumerable.Range(0, 300)
            .Select(r => Enumerable.Range(0, 300).Select(c => r * 300 + c).ToList())
            .ToList();
        expected[0][0] = -1;

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        message.ShouldContain("...");
        message.ShouldContain("difference");
        message.Length.ShouldBeLessThan(30_000);
    }

    [Fact]
    public void SmallItemBudgetAppliesAcrossNestingLevels()
    {
        using (MaxEnumerableItemsScope.Of(5))
        {
            var actual = new List<List<int>> { new() { 1, 2 }, new() { 3, 4 }, new() { 5, 6 } };
            var expected = new List<List<int>> { new() { 1, 2 }, new() { 3, 9 }, new() { 5, 6 } };

            var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

            message.ShouldContain("[[1, 2], [3, ...], ...]");
        }
    }

    [Fact]
    public void NestedCollectionsReportFirstDifferenceIndexWhenBudgetRunsOutBeforeIndexTen()
    {
        var actual = Enumerable.Range(0, 5)
            .Select(r => Enumerable.Range(0, 500).Select(c => r * 500 + c).ToList())
            .ToList();
        var expected = Enumerable.Range(0, 5)
            .Select(r => Enumerable.Range(0, 500).Select(c => r * 500 + c).ToList())
            .ToList();
        expected[4][0] = -1;

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        message.ShouldContain("first difference at index 4");
        message.Length.ShouldBeLessThan(20_000);
    }
}
