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

    [Fact]
    public void LongLinesAreShortenedAroundTheFirstDifference()
    {
        var expected = "<svg>\n" + string.Concat(Enumerable.Range(0, 600).Select(i => $"M{i} 4h7v1h-7z")) + "\n</svg>";
        var actual = expected.Replace("M500 4h7", "M500 4h8");

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;
        var lines = message.Split('\n').Select(line => line.TrimEnd()).ToArray();
        var expectedLine = Array.FindIndex(lines, line => line.TrimStart().StartsWith("Expected: ...", StringComparison.Ordinal));

        // The markers point at the changed character of the shortened lines.
        var column = lines[expectedLine].IndexOf("M500 4h7", StringComparison.Ordinal) + "M500 4h".Length;
        lines[expectedLine - 1].Length.ShouldBe(column + 1);
        lines[expectedLine + 1].IndexOf("M500 4h8", StringComparison.Ordinal).ShouldBe(column - "M500 4h".Length);
        lines[expectedLine + 2].Length.ShouldBe(column + 1);

        lines[expectedLine].ShouldEndWith("...");
        lines.Skip(expectedLine - 2).ShouldAllBe(line => line.Length < 150);
    }

    [Fact]
    public void ALongLineIsShortenedAroundItsDifferenceFromTheMostSimilarLine()
    {
        var prefix = new string('a', 500);

        var diff = GetDiffLines($"first\n{prefix}old\nlast", $"first\nadded\n{prefix}new\nlast");

        var shownPrefix = "..." + new string('a', 20);
        diff.ShouldBe(new[]
        {
            "first",
            $"Expected: {shownPrefix}old",
            "Actual:   added",
            $"Actual:   {shownPrefix}new",
            "last"
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALongLineIsShortenedAroundItsDifferenceFromALineThatIsNotShown(bool swapSides)
    {
        var prefix = new string('a', 500);
        var unrelated = string.Join("\n", Enumerable.Range(1, 20).Select(i => $"unrelated {i}"));
        var many = $"first\n{unrelated}\n{prefix}old\nlast";
        var one = $"first\n{prefix}new\nlast";

        var diff = swapSides ? GetDiffLines(one, many) : GetDiffLines(many, one);

        diff.ShouldContain(line => line.EndsWith("... and 1 more line(s)", StringComparison.Ordinal));
        diff.ShouldContain($"{(swapSides ? "Expected: " : "Actual:   ")}...{new string('a', 20)}new");
    }

    [Fact]
    public void LongContextLinesAreShortened()
    {
        var context = new string('a', 500);

        var diff = GetDiffLines($"{context}\nold", $"{context}\nnew");

        diff[0].ShouldBe(new string('a', 100) + "...");
    }

    [Fact]
    public void ALineEndingDifferenceIsShownOnALongLine()
    {
        var line = new string('a', 500);

        var diff = GetDiffLines($"{line}\r\nlast", $"{line}\nlast");

        var shownLine = "..." + new string('a', 20);
        diff.ShouldContain($"Expected: {shownLine}\\r");
        diff.ShouldContain($"Actual:   {shownLine}");
    }

    [Fact]
    public void ACarriageReturnWithinALineIsShownWithoutBreakingTheLine()
    {
        const string expected = "same\rline\na\rb\nz";
        const string actual = "same\rline\na\rc\nz";

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        // The markers point at the changed character, past the escaped carriage return.
        message.Replace(Environment.NewLine, "\n").ShouldEndWith(
            "\n          same\\rline" +
            "\n             ▼" +
            "\nExpected: a\\rb" +
            "\nActual:   a\\rc" +
            "\n             ▲" +
            "\n          z");
    }

    [Fact]
    public void ACarriageReturnAndLiteralEscapeTextLookDifferent()
    {
        const string expected = "a\\rb\nz";
        const string actual = "a\rb\nz";

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message
            .Replace(Environment.NewLine, "\n");

        message.ShouldContain("\"a\\rb\nz\"\n    but was\n\"a␍b\nz\"");
        message.ShouldEndWith(
            "\n           ▼" +
            "\nExpected: a\\rb" +
            "\nActual:   a␍b" +
            "\n           ▲" +
            "\n          z");
    }

    [Fact]
    public void MarkersFollowTheDisplayedWidthOfASharedCarriageReturn()
    {
        const string expected = "x\ra\rb\nz";
        const string actual = "x\ra\\rb\nz";

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        message.Replace(Environment.NewLine, "\n").ShouldEndWith(
            "\n             ▼" +
            "\nExpected: x␍a␍b" +
            "\nActual:   x␍a\\rb" +
            "\n             ▲" +
            "\n          z");
    }

    [Fact]
    public void OnlyTheAmbiguousLinesOfAChangeUseControlPictures()
    {
        var diff = GetDiffLines("a\rb\nc\rd\nz", "a\\rb\nc\re\nz");

        diff.ShouldBe(new[] { "Expected: a␍b", "Expected: c\\rd", "Actual:   a\\rb", "Actual:   c\\re", "z" });
    }

    [Fact]
    public void LiteralEscapeTextInContextDoesNotChangeOtherLines()
    {
        var diff = GetDiffLines("a\rb\nC:\\repo", "a␍b\nC:\\repo");

        diff.ShouldContain("Expected: a\\rb");
        diff.ShouldContain("Actual:   a␍b");
    }

    [Fact]
    public void AnExtraCarriageReturnAtTheEndOfALineIsShown()
    {
        var diff = GetDiffLines("a\r\nb", "a\r\r\nb");

        diff.ShouldContain("Expected: a\\r");
        diff.ShouldContain("Actual:   a\\r\\r");
    }

    [Fact]
    public void ShorteningDoesNotSplitSurrogatePairs()
    {
        var emoji = string.Concat(Enumerable.Repeat("\U0001F600", 300));

        var diff = GetDiffLines($"first\n{emoji}xold{emoji}", $"first\n{emoji}xnew{emoji}");

        // 20 characters before the difference start in the middle of an emoji.
        var shownPrefix = "..." + string.Concat(Enumerable.Repeat("\U0001F600", 10)) + "x";
        diff.ShouldContain(line => line.StartsWith($"Expected: {shownPrefix}old", StringComparison.Ordinal));
        diff.ShouldContain(line => line.StartsWith($"Actual:   {shownPrefix}new", StringComparison.Ordinal));
        diff.Count(line => line.EndsWith("\U0001F600...", StringComparison.Ordinal)).ShouldBe(2);
    }

    [Fact]
    public void ALongCombiningSequenceDoesNotHideTheDifference()
    {
        var sequence = "a" + new string('\u0301', 100);

        var diff = GetDiffLines($"first\n{sequence}old", $"first\n{sequence}new");

        diff.ShouldContain($"Expected: {sequence}old");
        diff.ShouldContain($"Actual:   {sequence}new");
    }

    // .NET Framework doesn't ignore the case of letters outside the BMP, so there the pair is a difference.
#if !NETFRAMEWORK
    [Fact]
    public void ASurrogatePairThatDiffersOnlyInCaseIsNotTheFirstDifference()
    {
        var letters = new string('a', 500);

        var diff = GetDiffLines(
            $"first\n\U00010400{letters}old",
            $"first\n\U00010428{letters}new",
            StringCompareShould.IgnoreCase);

        diff.ShouldContain($"Expected: ...{new string('a', 20)}old");
        diff.ShouldContain($"Actual:   ...{new string('a', 20)}new");
    }
#endif

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnUnpairedSurrogateDoesNotShiftOneOfTheLines(bool swapSides)
    {
        var letters = new string('a', 500);
        var unpaired = "\uD801xtail";
        var paired = "\uD801\uDC00tail";
        var (expected, actual) = swapSides ? (paired, unpaired) : (unpaired, paired);

        var diff = GetDiffLines($"first\n{letters}{expected}", $"first\n{letters}{actual}");

        // The two share the first half of the pair, so it is one of the 20 characters before the difference.
        var shownPrefix = "..." + new string('a', 19);
        diff.ShouldContain($"Expected: {shownPrefix}{expected}");
        diff.ShouldContain($"Actual:   {shownPrefix}{actual}");
    }

    [Theory]
    [InlineData("\u001b[1m")]
    [InlineData("\t")]
    [InlineData("\u00A0")]
    public void MarkersPointAtTheDifferenceAfterEscapedCharacters(string escaped)
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            $"first\n{escaped}new".ShouldBe($"first\n{escaped}old")).Message;
        var lines = message.Split('\n').Select(line => line.TrimEnd()).ToArray();
        var expectedLine = Array.FindIndex(lines, line => line.TrimStart().StartsWith("Expected: ", StringComparison.Ordinal));

        var column = lines[expectedLine].IndexOf("old", StringComparison.Ordinal);
        lines[expectedLine - 1].Length.ShouldBe(column + 1);
        lines[expectedLine + 1].IndexOf("new", StringComparison.Ordinal).ShouldBe(column);
        lines[expectedLine + 2].Length.ShouldBe(column + 1);
        lines[expectedLine].ShouldNotContain(escaped);
    }

    [Theory]
    [InlineData("\U0001F600\a")]
    [InlineData("\U0001F600\u200D\a")]
    [InlineData("\U0001F600\u200D\t")]
    public void MarkersCountAnEscapedCharacterAfterAnEmoji(string prefix)
    {
        var message = Should.Throw<ShouldAssertException>(() => $"first\n{prefix}new".ShouldBe($"first\n{prefix}old")).Message;
        var lines = message.Split('\n').Select(line => line.TrimEnd()).ToArray();
        var expectedLine = Array.FindIndex(lines, line => line.TrimStart().StartsWith("Expected: ", StringComparison.Ordinal));

        // The emoji is two columns wide, and the escaped character is two more.
        var column = "Expected: ".Length + 4;
        lines[expectedLine - 1].Length.ShouldBe(column + 1);
        lines[expectedLine + 2].Length.ShouldBe(column + 1);
    }

    [Theory]
    [InlineData("\t", "\\t", "␉")]
    [InlineData("\u001b", "\\u001B", "␛")]
    [InlineData("\u0085", "\\u0085", "<U+0085>")]
    [InlineData("\u00A0", "\\u00A0", "<U+00A0>")]
    public void AnEscapedCharacterAndLiteralEscapeTextLookDifferent(string character, string literal, string shown)
    {
        var diff = GetDiffLines($"a{literal}b\nz", $"a{character}b\nz");

        diff.ShouldContain($"Expected: a{literal}b");
        diff.ShouldContain($"Actual:   a{shown}b");
    }

    [Theory]
    [InlineData(EscapeStyle.Descriptive, "\t", "<TAB>", "\\t")]
    [InlineData(EscapeStyle.Descriptive, "\r", "<CR>", "\\r")]
    [InlineData(EscapeStyle.Descriptive, "\u00A0", "<U+00A0>", "\\u00A0")]
    [InlineData(EscapeStyle.ControlPictures, "\t", "␉", "\\t")]
    [InlineData(EscapeStyle.ControlPictures, "\u00A0", "\\u00A0", "<U+00A0>")]
    public void AnEscapedCharacterAndTheSameTextLookDifferentInEveryStyle(
        EscapeStyle style, string character, string literal, string shown)
    {
        using var _ = EscapeStyleScope.For(style);

        var diff = GetDiffLines($"a{literal}b\nz", $"a{character}b\nz");

        diff.ShouldContain($"Expected: a{literal}b");
        diff.ShouldContain($"Actual:   a{shown}b");
    }

    [Fact]
    public void AMovedLineKeepsItsUsualEscapes()
    {
        var diff = GetDiffLines("\ta\n\tb\nz", "\tb\n\ta\nz");

        diff.ShouldContain(line => line.Contains(@"\ta"));
        diff.ShouldNotContain(line => line.Contains('␉'));
    }

    [Fact]
    public void ControlCharactersInTheDiffFollowTheEscapeStyle()
    {
        using var _ = EscapeStyleScope.For(EscapeStyle.Descriptive);

        var diff = GetDiffLines("first\n\told", "first\n\tnew");

        diff.ShouldContain("Expected: <TAB>old");
        diff.ShouldContain("Actual:   <TAB>new");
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
