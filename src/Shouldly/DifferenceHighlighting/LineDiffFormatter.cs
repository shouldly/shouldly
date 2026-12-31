using System.Globalization;

namespace Shouldly.DifferenceHighlighting;

class LineDiffFormatter
{
    private const int MaxContextLines = 2;

    // Cap on the changed lines shown per side. The differ runs on untruncated values, so
    // without this a pair of large, wholly different documents would echo both in full.
    private const int MaxChangedLines = 20;

    // Longer lines are cut to a window around their first difference, so a file with one very
    // long line (SVG, minified JSON) stays readable. The sizes match the single-line diff.
    private const int MaxLineLength = 100;
    private const int MaxCharsBeforeDifference = 20;

    // Limit the table used to align the lines between the common prefix and suffix.
    // Large unmatched regions still get a bounded preview without line alignment.
    private const int MaxLcsCells = 250_000;

    private readonly Case _caseSensitivity;
    private readonly StringComparer _lineComparer;

    public LineDiffFormatter(Case caseSensitivity)
    {
        _caseSensitivity = caseSensitivity;
        _lineComparer = caseSensitivity == Case.Insensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    }

    private const string ExpectedPrefix = "Expected: ";
    private const string ActualPrefix =   "Actual:   ";
    private static readonly string ContextPrefix = new(' ', ExpectedPrefix.Length);

    public string FormatLineDiff(string expected, string actual)
    {
        var expectedLines = expected.Split('\n');
        var actualLines = actual.Split('\n');

        // Find common prefix/suffix lines
        var commonPrefixLines = FindCommonPrefixLineCount(expectedLines, actualLines);
        var commonSuffixLines = FindCommonSuffixLineCount(expectedLines, actualLines, commonPrefixLines);

        // Align the middle so equal lines between distant changes become context, not changes.
        // With no common line in the middle this yields exactly one hunk equal to the old block.
        var hunks = FindHunks(
            expectedLines, commonPrefixLines, expectedLines.Length - commonSuffixLines,
            actualLines, commonPrefixLines, actualLines.Length - commonSuffixLines, out var alignmentSkipped);

        var sb = new StringBuilder();

        var downMarker = ShouldlyConfiguration.DiffStyle == DiffStyle.Unicode ? '▼' : 'v';
        var upMarker = ShouldlyConfiguration.DiffStyle == DiffStyle.Unicode ? '▲' : '^';

        // The changed-line cap is shared by all hunks, so it applies to lines that really changed.
        var expectedBudget = MaxChangedLines;
        var actualBudget = MaxChangedLines;
        var printedUpTo = 0; // First expected line after the context already shown.
        var omittedHunks = 0;

        for (var h = 0; h < hunks.Count; h++)
        {
            var hunk = hunks[h];
            var removedCount = hunk.ExpectedEnd - hunk.ExpectedStart;
            var addedCount = hunk.ActualEnd - hunk.ActualStart;
            var visibleExpected = Math.Min(removedCount, expectedBudget);
            var visibleActual = Math.Min(addedCount, actualBudget);
            if (visibleExpected == 0 && visibleActual == 0 && (removedCount != 0 || addedCount != 0))
            {
                omittedHunks++;
                continue;
            }

            // The most similar line can be one that isn't shown, so compare with all of the other side's.
            var shownExpected = ShortenChangedLines(
                expectedLines, hunk.ExpectedStart, visibleExpected, actualLines, hunk.ActualStart, addedCount);
            var shownActual = ShortenChangedLines(
                actualLines, hunk.ActualStart, visibleActual, expectedLines, hunk.ExpectedStart, removedCount);

            DistinguishEscapedCharacters(shownExpected, shownActual);

            // Only place character markers when both lines will be visible.
            var charDiffPos = removedCount == 1 && addedCount == 1 && visibleExpected == 1 && visibleActual == 1
                ? FindFirstCharDifference(shownExpected[0], shownActual[0])
                : -1;

            // Keep context clear of the previous change, including changes hidden by the budget.
            var previousEnd = h == 0 ? 0 : hunks[h - 1].ExpectedEnd;
            var contextStart = Math.Max(Math.Max(printedUpTo, previousEnd), hunk.ExpectedStart - MaxContextLines);
            if (contextStart > printedUpTo)
                sb.AppendLine($"{ContextPrefix}...");

            for (var i = contextStart; i < hunk.ExpectedStart; i++)
            {
                sb.AppendLine($"{ContextPrefix}{DisplayLine(ShortenLine(expectedLines[i], 0))}");
            }

            // Down marker above expected line
            if (charDiffPos >= 0)
            {
                sb.Append(' ', charDiffPos + ExpectedPrefix.Length);
                sb.AppendLine(downMarker.ToString());
            }

            // Expected lines (removed from expected)
            AppendChangedLines(sb, shownExpected, removedCount, ExpectedPrefix, ref expectedBudget);

            // Actual lines (added in actual)
            AppendChangedLines(sb, shownActual, addedCount, ActualPrefix, ref actualBudget);

            // Up marker below actual line
            if (charDiffPos >= 0)
            {
                sb.Append(' ', charDiffPos + ActualPrefix.Length);
                sb.AppendLine(upMarker.ToString());
            }

            // Trailing context, stopping where the next hunk begins
            var nextStart = h + 1 < hunks.Count ? hunks[h + 1].ExpectedStart : expectedLines.Length;
            var contextEnd = hunk.ExpectedEnd + Math.Min(MaxContextLines, nextStart - hunk.ExpectedEnd);
            for (var i = hunk.ExpectedEnd; i < contextEnd; i++)
            {
                sb.AppendLine($"{ContextPrefix}{DisplayLine(ShortenLine(expectedLines[i], 0))}");
            }

            printedUpTo = contextEnd;
        }

        if (omittedHunks > 0)
            sb.AppendLine($"{ContextPrefix}... and {omittedHunks} more changed section(s) not shown");
        else if (printedUpTo < expectedLines.Length)
            sb.AppendLine($"{ContextPrefix}...");

        if (alignmentSkipped)
            sb.AppendLine($"{ContextPrefix}Line alignment skipped for the large unmatched region.");

        // Remove final newline
        if (sb.Length > 0 && sb[^1] == '\n')
            sb.Length -= Environment.NewLine.Length;

        return sb.ToString();
    }

    private static void AppendChangedLines(StringBuilder sb, string[] shownLines, int count, string prefix, ref int budget)
    {
        budget -= shownLines.Length;

        foreach (var line in shownLines)
        {
            sb.AppendLine($"{prefix}{DisplayLine(line)}");
        }

        var hidden = count - shownLines.Length;
        if (hidden > 0)
            sb.AppendLine($"{prefix}... and {hidden} more line(s)");
    }

    private string[] ShortenChangedLines(
        string[] lines, int start, int count,
        string[] otherLines, int otherStart, int otherCount)
    {
        var shortened = new string[count];
        for (var i = 0; i < count; i++)
        {
            var line = lines[start + i];

            // The lines of a hunk aren't paired up, so take the other side's most similar line:
            // the one that starts to differ last.
            var firstDifference = 0;
            for (var j = 0; j < otherCount; j++)
            {
                var other = otherLines[otherStart + j];
                if (Math.Max(line.Length, other.Length) > MaxLineLength && !LinesEqual(line, other))
                    firstDifference = Math.Max(firstDifference, FindCommonPrefixLength(line, other));
            }

            shortened[i] = ShortenLine(line, Math.Max(0, firstDifference - MaxCharsBeforeDifference));
        }
        return shortened;
    }

    private static string ShortenLine(string line, int start)
    {
        if (start == 0 && line.Length <= MaxLineLength)
            return line;

        // Don't cut through a surrogate pair or a combining sequence. Rounding outwards keeps
        // the difference in the window, however long the sequences are.
        var clusterStarts = StringInfo.ParseCombiningCharacters(line);
        var end = FindClusterStart(clusterStarts, start + MaxLineLength, roundUp: true) ?? line.Length;
        start = FindClusterStart(clusterStarts, start, roundUp: false) ?? 0;

        return (start > 0 ? "..." : "") + line[start..end] + (end < line.Length ? "..." : "");
    }

    private static int? FindClusterStart(int[] clusterStarts, int index, bool roundUp)
    {
        var found = Array.BinarySearch(clusterStarts, index);
        if (found < 0)
            found = roundUp ? ~found : ~found - 1;
        return found >= 0 && found < clusterStarts.Length ? clusterStarts[found] : null;
    }

    private int FindCommonPrefixLength(string a, string b)
    {
        var comparison = _caseSensitivity == Case.Insensitive
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        var minLen = Math.Min(a.Length, b.Length);
        var i = 0;
        while (i < minLen)
        {
            // Surrogate pairs only have a case as a whole. Both sides must have one, so that the
            // result doesn't depend on which side is passed first.
            var length = i + 1 < minLen && char.IsSurrogatePair(a, i) && char.IsSurrogatePair(b, i) ? 2 : 1;
            if (string.Compare(a, i, b, i, length, comparison) != 0)
                return i;
            i += length;
        }
        return minLen;
    }

    // A real tab and the two characters "\t" look identical once the tab is escaped.
    // Only change the lines that collide, after shortening and before placing markers.
    private void DistinguishEscapedCharacters(string[] expected, string[] actual)
    {
        // The same line on both sides is no collision, so a moved line keeps its usual escapes.
        var collisions = new HashSet<string>(
            expected.Concat(actual)
                .Distinct(_lineComparer)
                .GroupBy(DisplayLine, _lineComparer)
                .Where(lines => lines.Count() > 1)
                .Select(lines => lines.Key),
            _lineComparer);
        if (collisions.Count == 0)
            return;

        ShowEscapedCharacters(expected);
        ShowEscapedCharacters(actual);

        void ShowEscapedCharacters(string[] lines)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (collisions.Contains(DisplayLine(lines[i])))
                    lines[i] = lines[i].EscapeCharacters(useFallback: true);
            }
        }
    }

    // Escapes the same characters that the marker column counts at their escaped width,
    // so the markers stay in line with the text.
    private static string DisplayLine(string line) => line.EscapeCharacters();

    private int FindFirstCharDifference(string a, string b)
    {
        return GraphemeClusterHelper.FindFirstClusterDifference(a, b, _caseSensitivity);
    }

    private int FindCommonPrefixLineCount(string[] expected, string[] actual)
    {
        var minLen = Math.Min(expected.Length, actual.Length);
        for (var i = 0; i < minLen; i++)
        {
            if (!LinesEqual(expected[i], actual[i]))
                return i;
        }
        return minLen;
    }

    private int FindCommonSuffixLineCount(string[] expected, string[] actual, int prefixCount)
    {
        var maxSuffix = Math.Min(expected.Length, actual.Length) - prefixCount;
        for (var i = 0; i < maxSuffix; i++)
        {
            if (!LinesEqual(
                    expected[expected.Length - 1 - i],
                    actual[actual.Length - 1 - i]))
                return i;
        }
        return maxSuffix;
    }

    private bool LinesEqual(string a, string b) => _lineComparer.Equals(a, b);

    /// <summary>
    /// Splits [eStart, eEnd) x [aStart, aEnd) into change hunks using a line-level LCS.
    /// Falls back to a single hunk covering the whole region when one side is empty
    /// or the LCS table would exceed <see cref="MaxLcsCells"/>.
    /// </summary>
    private List<Hunk> FindHunks(
        string[] expected, int eStart, int eEnd,
        string[] actual, int aStart, int aEnd,
        out bool alignmentSkipped)
    {
        var n = eEnd - eStart;
        var m = aEnd - aStart;
        var hunks = new List<Hunk>();

        alignmentSkipped = n > 0 && m > 0 && (n + 1L) * (m + 1L) > MaxLcsCells;
        if (n == 0 || m == 0 || alignmentSkipped)
        {
            hunks.Add(new Hunk(eStart, eEnd, aStart, aEnd));
            return hunks;
        }

        // Intern lines to ints with the same equality as LinesEqual (raw text, so '\r' still counts).
        var ids = new Dictionary<string, int>(_lineComparer);
        var a = new int[n];
        var b = new int[m];
        for (var i = 0; i < n; i++) a[i] = GetLineId(ids, expected[eStart + i]);
        for (var j = 0; j < m; j++) b[j] = GetLineId(ids, actual[aStart + j]);

        // lcs[i * width + j] = LCS length of a[i..] and b[j..]
        var width = m + 1;
        var lcs = new int[(n + 1) * width];
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = m - 1; j >= 0; j--)
            {
                lcs[i * width + j] = a[i] == b[j]
                    ? lcs[(i + 1) * width + j + 1] + 1
                    : Math.Max(lcs[(i + 1) * width + j], lcs[i * width + j + 1]);
            }
        }

        // Walk the table, grouping consecutive non-matching steps into hunks.
        int x = 0, y = 0, hunkX = -1, hunkY = -1;
        while (x < n || y < m)
        {
            if (x < n && y < m && a[x] == b[y])
            {
                if (hunkX >= 0)
                {
                    hunks.Add(new Hunk(eStart + hunkX, eStart + x, aStart + hunkY, aStart + y));
                    hunkX = hunkY = -1;
                }
                x++;
                y++;
                continue;
            }

            if (hunkX < 0)
            {
                hunkX = x;
                hunkY = y;
            }

            if (y >= m || (x < n && lcs[(x + 1) * width + y] >= lcs[x * width + y + 1]))
                x++;
            else
                y++;
        }

        if (hunkX >= 0)
            hunks.Add(new Hunk(eStart + hunkX, eEnd, aStart + hunkY, aEnd));

        return hunks;
    }

    private static int GetLineId(Dictionary<string, int> ids, string line)
    {
        if (!ids.TryGetValue(line, out var id))
        {
            id = ids.Count;
            ids.Add(line, id);
        }
        return id;
    }

    private readonly struct Hunk
    {
        public Hunk(int expectedStart, int expectedEnd, int actualStart, int actualEnd)
        {
            ExpectedStart = expectedStart;
            ExpectedEnd = expectedEnd;
            ActualStart = actualStart;
            ActualEnd = actualEnd;
        }

        public int ExpectedStart { get; }
        public int ExpectedEnd { get; }
        public int ActualStart { get; }
        public int ActualEnd { get; }
    }

}
