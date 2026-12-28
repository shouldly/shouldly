namespace Shouldly.DifferenceHighlighting;

class FormattedDetailedDifferenceString
{
    private readonly string _actualValue;
    private readonly string _expectedValue;
    private readonly Case _caseSensitivity;
    private readonly bool _expectedPrefixEllipsis;
    private readonly bool _expectedSuffixEllipsis;
    private readonly bool _actualPrefixEllipsis;
    private readonly bool _actualSuffixEllipsis;

    internal FormattedDetailedDifferenceString(
        string actualValue,
        string expectedValue,
        Case? caseSensitivity,
        bool expectedPrefixEllipsis = false,
        bool expectedSuffixEllipsis = false,
        bool actualPrefixEllipsis = false,
        bool actualSuffixEllipsis = false)
    {
        _actualValue = actualValue;
        _expectedValue = expectedValue;
        _caseSensitivity = caseSensitivity ?? Case.Sensitive;
        _expectedPrefixEllipsis = expectedPrefixEllipsis;
        _expectedSuffixEllipsis = expectedSuffixEllipsis;
        _actualPrefixEllipsis = actualPrefixEllipsis;
        _actualSuffixEllipsis = actualSuffixEllipsis;
    }

    public override string? ToString() => GenerateFormattedString();

    public string? GenerateFormattedString()
    {
        // Track the effective escape style used per side (null = global default)
        EscapeStyle? expectedEscapeStyle = null;
        EscapeStyle? actualEscapeStyle = null;

        var expectedDisplay = BuildDisplayString(_expectedValue, _expectedPrefixEllipsis, _expectedSuffixEllipsis);
        var actualDisplay = BuildDisplayString(_actualValue, _actualPrefixEllipsis, _actualSuffixEllipsis);

        // Detect collision: display strings look identical but source strings differ
        // This happens when one has real control chars and the other has literal escape text
        if (expectedDisplay == actualDisplay && _expectedValue != _actualValue)
        {
            var expectedHasControlChars = _expectedValue.Any(c => c.NeedsEscaping());
            var actualHasControlChars = _actualValue.Any(c => c.NeedsEscaping());

            // Use ASCII-safe descriptive names when DiffStyle is Ascii, otherwise Unicode control pictures
            var fallbackEscape = ShouldlyConfiguration.DiffStyle == DiffStyle.Ascii
                ? EscapeStyle.Descriptive
                : EscapeStyle.ControlPictures;

            if (expectedHasControlChars && !actualHasControlChars)
            {
                expectedEscapeStyle = fallbackEscape;
                expectedDisplay = BuildDisplayString(_expectedValue, _expectedPrefixEllipsis, _expectedSuffixEllipsis, fallbackEscape);
            }
            else if (actualHasControlChars && !expectedHasControlChars)
            {
                actualEscapeStyle = fallbackEscape;
                actualDisplay = BuildDisplayString(_actualValue, _actualPrefixEllipsis, _actualSuffixEllipsis, fallbackEscape);
            }
            else if (expectedHasControlChars && actualHasControlChars)
            {
                expectedEscapeStyle = fallbackEscape;
                actualEscapeStyle = fallbackEscape;
                expectedDisplay = BuildDisplayString(_expectedValue, _expectedPrefixEllipsis, _expectedSuffixEllipsis, fallbackEscape);
                actualDisplay = BuildDisplayString(_actualValue, _actualPrefixEllipsis, _actualSuffixEllipsis, fallbackEscape);
            }
        }

        // Split into grapheme clusters for alignment
        var expectedClusters = GraphemeClusterHelper.GetGraphemeClusters(_expectedValue);
        var actualClusters = GraphemeClusterHelper.GetGraphemeClusters(_actualValue);

        // Find diff region via prefix/suffix matching on clusters
        var commonPrefixLen = FindCommonClusterPrefixLength(expectedClusters, actualClusters);
        var commonSuffixLen = FindCommonClusterSuffixLength(expectedClusters, actualClusters, commonPrefixLen);

        var expectedDiffEnd = expectedClusters.Length - commonSuffixLen;
        var actualDiffEnd = actualClusters.Length - commonSuffixLen;

        // Extract diff region clusters
        var expectedDiffClusters = SubArray(expectedClusters, commonPrefixLen, expectedDiffEnd);
        var actualDiffClusters = SubArray(actualClusters, commonPrefixLen, actualDiffEnd);

        // Run alignment on grapheme clusters
        var (expectedEdits, actualEdits) = EditDistanceAligner.AlignClusters(
            expectedDiffClusters, actualDiffClusters, _caseSensitivity);

        // Suppress markers when alignment was skipped (too large) or strings are too different
        var showMarkers = false;
        if (expectedEdits != null && actualEdits != null)
        {
            var totalClusters = expectedClusters.Length + actualClusters.Length;
            var editCount = CountEdits(expectedEdits) + CountEdits(actualEdits);
            showMarkers = totalClusters > 0 && editCount * 2 <= totalClusters;

            // A region that differs only in Unicode normalization renders identically on both
            // lines, so the markers (and codepoint hint) are the only visible sign of the
            // difference — show them however large the edit is relative to the string.
            if (!showMarkers && totalClusters > 0)
                showMarkers = UnicodeNormalization.DifferOnlyInNormalization(
                    string.Concat(expectedDiffClusters), string.Concat(actualDiffClusters), _caseSensitivity);
        }

        var sb = new StringBuilder();
        var prefix = "Expected: ";

        if (showMarkers)
        {
            // Compute display offset to the start of the diff region per side — each side
            // may have a different ellipsis prefix, escape style, or cluster widths.
            var expectedDisplayDiffStart = ComputeDisplayOffset(expectedClusters, commonPrefixLen, _expectedPrefixEllipsis, expectedEscapeStyle);
            var actualDisplayDiffStart = ComputeDisplayOffset(actualClusters, commonPrefixLen, _actualPrefixEllipsis, actualEscapeStyle);

            var downMarker = ShouldlyConfiguration.DiffStyle == DiffStyle.Unicode ? '▼' : 'v';
            var upMarker = ShouldlyConfiguration.DiffStyle == DiffStyle.Unicode ? '▲' : '^';

            var expectedMarkerOffset = prefix.Length + expectedDisplayDiffStart;
            var actualMarkerOffset = "Actual:   ".Length + actualDisplayDiffStart;

            // Top markers (expected edits) — one marker per display column of each edited cluster
            var topMarkers = BuildClusterMarkerLine(downMarker, expectedDiffClusters, expectedEdits!, expectedEscapeStyle);
            if (topMarkers.Length > 0)
            {
                sb.Append(' ', expectedMarkerOffset);
                sb.AppendMessageLine(topMarkers);
            }

            sb.AppendMessageLine($"{prefix}{expectedDisplay}");
            sb.Append($"Actual:   {actualDisplay}");

            // Bottom markers (actual edits)
            var bottomMarkers = BuildClusterMarkerLine(upMarker, actualDiffClusters, actualEdits!, actualEscapeStyle);
            if (bottomMarkers.Length > 0)
            {
                sb.AppendMessageLine();
                sb.Append(' ', actualMarkerOffset);
                sb.Append(bottomMarkers);
            }

            // Codepoint hints for visually ambiguous clusters
            var charOffsetOfDiff = ComputeCharOffset(expectedClusters, commonPrefixLen);
            var codepointHint = BuildClusterCodepointHint(
                expectedDiffClusters, expectedEdits!,
                actualDiffClusters, actualEdits!,
                charOffsetOfDiff);
            if (codepointHint != null)
            {
                sb.AppendMessageLine();
                sb.Append(codepointHint);
            }
        }
        else
        {
            sb.AppendMessageLine($"{prefix}{expectedDisplay}");
            sb.Append($"Actual:   {actualDisplay}");
        }

        return sb.ToString();
    }

    private static string BuildDisplayString(string value, bool prefixEllipsis, bool suffixEllipsis, EscapeStyle? escapeStyleOverride = null)
    {
        var sb = new StringBuilder();

        if (prefixEllipsis)
            sb.Append("...");

        sb.Append('"');

        foreach (var c in value)
        {
            if (c.NeedsEscaping())
                sb.Append(c.ToSafeString(escapeStyleOverride));
            else
                sb.Append(c);
        }

        sb.Append('"');

        if (suffixEllipsis)
            sb.Append("...");

        return sb.ToString();
    }

    /// <summary>
    /// Converts a grapheme-cluster index into a UTF-16 char offset in the original string,
    /// so it can be reported alongside other "index" values in the codebase.
    /// </summary>
    private static int ComputeCharOffset(string[] clusters, int clusterIndex)
    {
        var offset = 0;
        var len = Math.Min(clusterIndex, clusters.Length);
        for (var i = 0; i < len; i++)
            offset += clusters[i].Length;
        return offset;
    }

    /// <summary>
    /// Computes the display column offset from the start of the quoted string to
    /// the given cluster index, accounting for ellipsis prefix, quote char,
    /// and the display width of each preceding cluster.
    /// </summary>
    private static int ComputeDisplayOffset(string[] clusters, int clusterIndex, bool prefixEllipsis, EscapeStyle? escapeStyle)
    {
        // Account for optional "..." prefix and opening quote
        var offset = prefixEllipsis ? 4 : 1;

        var len = Math.Min(clusterIndex, clusters.Length);
        for (var i = 0; i < len; i++)
        {
            offset += GraphemeClusterHelper.ClusterDisplayWidth(clusters[i], escapeStyle);
        }

        return offset;
    }

    /// <summary>
    /// Builds a marker line where each edited cluster gets markers spanning its display width.
    /// </summary>
    private static string BuildClusterMarkerLine(char marker, string[] clusters, bool[] edits, EscapeStyle? escapeStyle)
    {
        var markerSb = new StringBuilder();
        for (var i = 0; i < clusters.Length; i++)
        {
            var w = GraphemeClusterHelper.ClusterDisplayWidth(clusters[i], escapeStyle);
            if (w == 0) w = 1; // Ensure zero-width clusters still get a marker
            if (edits[i])
                markerSb.Append(marker, w);
            else
                markerSb.Append(' ', w);
        }

        // Trim trailing spaces
        while (markerSb.Length > 0 && markerSb[markerSb.Length - 1] == ' ')
            markerSb.Length--;

        return markerSb.ToString();
    }

    private static int CountEdits(bool[] edits)
    {
        var count = 0;
        foreach (var e in edits)
            if (e) count++;
        return count;
    }

    private int FindCommonClusterPrefixLength(string[] expected, string[] actual)
    {
        var minLen = Math.Min(expected.Length, actual.Length);
        for (var i = 0; i < minLen; i++)
        {
            if (!GraphemeClusterHelper.ClustersEqual(expected[i], actual[i], _caseSensitivity))
                return i;
        }
        return minLen;
    }

    private int FindCommonClusterSuffixLength(string[] expected, string[] actual, int commonPrefixLength)
    {
        var maxSuffixLen = Math.Min(expected.Length, actual.Length) - commonPrefixLength;
        for (var i = 0; i < maxSuffixLen; i++)
        {
            if (!GraphemeClusterHelper.ClustersEqual(
                    expected[expected.Length - 1 - i],
                    actual[actual.Length - 1 - i],
                    _caseSensitivity))
                return i;
        }
        return maxSuffixLen;
    }

    private static string[] SubArray(string[] source, int start, int end)
    {
        var length = end - start;
        if (length <= 0) return [];
        var result = new string[length];
        Array.Copy(source, start, result, 0, length);
        return result;
    }

    private static string? BuildClusterCodepointHint(
        string[] expectedClusters, bool[] expectedEdits,
        string[] actualClusters, bool[] actualEdits,
        int regionStartIndex)
    {
        var expectedEditedClusters = GetEditedClusters(expectedClusters, expectedEdits);
        var actualEditedClusters = GetEditedClusters(actualClusters, actualEdits);

        // Only show hint when the edit is small and contains visually ambiguous clusters
        var hasAmbiguous = expectedEditedClusters.Any(GraphemeClusterHelper.IsClusterVisuallyAmbiguous)
                        || actualEditedClusters.Any(GraphemeClusterHelper.IsClusterVisuallyAmbiguous);
        if (!hasAmbiguous) return null;
        if (expectedEditedClusters.Count > 3 || actualEditedClusters.Count > 3) return null;

        var sb = new StringBuilder();
        sb.Append($"Difference at index {regionStartIndex}: ");

        if (expectedEditedClusters.Count > 0)
            sb.Append(GraphemeClusterHelper.FormatClusterCodepoints(expectedEditedClusters));
        else
            sb.Append("(empty)");

        sb.Append(" vs ");

        if (actualEditedClusters.Count > 0)
            sb.Append(GraphemeClusterHelper.FormatClusterCodepoints(actualEditedClusters));
        else
            sb.Append("(empty)");

        return sb.ToString();
    }

    private static List<string> GetEditedClusters(string[] clusters, bool[] edits)
    {
        var result = new List<string>(Math.Min(clusters.Length, 4));
        for (var i = 0; i < clusters.Length && i < edits.Length; i++)
        {
            if (edits[i])
                result.Add(clusters[i]);
        }
        return result;
    }
}
