namespace Shouldly.Tests.Strings;

public class LineDiffScenarios
{
    [Fact]
    public void ShowsBothDistantChangesWithoutMarkingUnchangedLines()
    {
        var expected = string.Join("\n", Enumerable.Range(1, 40).Select(i => $"line {i}"));
        var actual = expected
            .Replace("line 5\n", "LINE five\n")
            .Replace("line 35\n", "LINE thirtyfive\n");

        var diff = GetDiffLines(expected, actual);

        diff.ShouldContain("Expected: line 5");
        diff.ShouldContain("Actual:   LINE five");
        diff.ShouldContain("Expected: line 35");
        diff.ShouldContain("Actual:   LINE thirtyfive");
        diff.ShouldNotContain("Expected: line 10");
        diff.ShouldNotContain("Actual:   line 10");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LaterChangesStillUseTheOtherSidesRemainingBudget(bool swapSides)
    {
        var withRemovals = string.Join("\n", new[] { "first" }
            .Concat(Enumerable.Range(1, 20).Select(i => $"old {i}"))
            .Concat(new[] { "anchor one", "hidden removal", "anchor two", "last" }));
        var withAddition = "first\nanchor one\nanchor two\nlate addition\nlast";

        var diff = swapSides ? GetDiffLines(withAddition, withRemovals) : GetDiffLines(withRemovals, withAddition);

        diff.ShouldContain(swapSides ? "Expected: late addition" : "Actual:   late addition");
        diff.ShouldContain("... and 1 more changed section(s) not shown");
        diff.ShouldNotContain("hidden removal");
    }

    [Fact]
    public void TreatsCaseInsensitiveMatchesBetweenChangesAsContext()
    {
        var diff = GetDiffLines("first\nold one\nKeep this\nold two\nlast",
            "first\nnew one\nKEEP THIS\nnew two\nlast", StringCompareShould.IgnoreCase);

        diff.ShouldContain("Keep this");
        diff.ShouldNotContain("Expected: Keep this");
        diff.ShouldNotContain("Actual:   KEEP THIS");
    }

    [Fact]
    public void EqualMultilineValuesStillMatchIgnoringCase()
    {
        "FIRST\nSECOND".ShouldBe("first\nsecond", StringCompareShould.IgnoreCase);
    }

    [Fact]
    public void MarksApproximateOutputWhenTheAlignmentWouldBeTooLarge()
    {
        var shared = string.Join("\n", Enumerable.Range(1, 600).Select(i => $"shared line {i}"));

        var diff = GetDiffLines($"old start\n{shared}\nold end", $"new start\n{shared}\nnew end");

        diff.ShouldContain("Expected: old start");
        diff.ShouldContain("Actual:   new start");
        diff.ShouldContain("Expected: ... and 582 more line(s)");
        diff.ShouldContain("Line alignment skipped for the large unmatched region.");
    }

    [Fact]
    public void AdjacentChangesKeepTheExistingOrderAndContext()
    {
        var diff = GetDiffLines("first\nold one\nold two\nlast", "first\nnew one\nnew two\nlast");

        diff.ShouldBe(new[]
        {
            "first",
            "Expected: old one",
            "Expected: old two",
            "Actual:   new one",
            "Actual:   new two",
            "last"
        });
    }

    private static string[] GetDiffLines(string expected, string actual, StringCompareShould sensitivity = 0)
    {
        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected, sensitivity)).Message;
        return message.Split('\n')
            .Select(line => line.Trim())
            .SkipWhile(line => line != "difference")
            .Skip(1)
            .ToArray();
    }
}
