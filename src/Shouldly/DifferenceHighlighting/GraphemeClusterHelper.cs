using System.Globalization;

namespace Shouldly.DifferenceHighlighting;

static class GraphemeClusterHelper
{
    /// <summary>
    /// Splits a string into grapheme clusters using StringInfo.GetTextElementEnumerator.
    /// Each element in the returned array is a single user-perceived character (which may
    /// be multiple UTF-16 chars, e.g. emoji with skin tone modifiers, flag sequences).
    /// </summary>
    internal static string[] GetGraphemeClusters(string value)
    {
        // Pre-size: cluster count <= char count (equality for pure ASCII)
        var clusters = new List<string>(value.Length);
        var enumerator = StringInfo.GetTextElementEnumerator(value);
        while (enumerator.MoveNext())
        {
            clusters.Add(enumerator.GetTextElement());
        }

        // Post-process: merge emoji sequences that older .NET runtimes (e.g. net48)
        // don't recognize as single grapheme clusters. Modern .NET (8+) handles these
        // natively, but net48's StringInfo uses an older Unicode standard.
        // Fast-path: skip merge entirely when no surrogate pairs exist (pure BMP text).
        if (!ContainsAnySurrogatePairs(value))
            return [.. clusters];

        return MergeEmojiSequences(clusters);
    }

    private static bool ContainsAnySurrogatePairs(string value)
    {
        // Take the slow path for any surrogate code unit — including a lone trailing
        // high surrogate from malformed input — so emoji-aware cluster merging runs.
        for (var i = 0; i < value.Length; i++)
        {
            if (char.IsSurrogate(value[i]))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Merges adjacent clusters that form a single visual emoji:
    /// - Regional indicator pairs (flag emoji like 🇫🇷)
    /// - Emoji + skin tone modifier (👋🏽)
    /// - Emoji + variation selector (❤️)
    /// - ZWJ sequences (emoji joined by U+200D)
    /// </summary>
    private static string[] MergeEmojiSequences(List<string> clusters)
    {
        if (clusters.Count <= 1) return [.. clusters];

        var merged = new List<string>(clusters.Count);
        var i = 0;
        while (i < clusters.Count)
        {
            var current = clusters[i];

            // Try to merge with subsequent clusters
            while (i + 1 < clusters.Count && ShouldMergeWithNext(current, clusters[i + 1]))
            {
                i++;
                current += clusters[i];
            }

            merged.Add(current);
            i++;
        }

        return [.. merged];
    }

    private static bool ShouldMergeWithNext(string current, string next)
    {
        // Merge regional indicator pairs into flag emoji
        if (IsRegionalIndicator(current) && IsRegionalIndicator(next))
            return true;

        // Merge emoji + skin tone modifier
        if (ContainsSurrogatePairEmoji(current) && IsSkinToneModifier(next))
            return true;

        // Merge emoji + variation selector (U+FE0F or U+FE0E)
        if (next.Length == 1 && (next[0] == '\uFE0F' || next[0] == '\uFE0E'))
            return true;

        // Merge ZWJ sequences: current + ZWJ + next emoji
        if (next.Length == 1 && next[0] == '\u200D') // ZWJ
            return true;
        // An escaped character is shown as text of its own, so it never joins the emoji before it.
        if (current.Length > 0 && current[current.Length - 1] == '\u200D' && !next[0].NeedsEscaping())
            return true;

        return false;
    }

    private static bool IsRegionalIndicator(string cluster)
    {
        // Regional indicators are U+1F1E6 to U+1F1FF, each encoded as a surrogate pair
        if (cluster.Length < 2) return false;
        if (!char.IsHighSurrogate(cluster[0]) || !char.IsLowSurrogate(cluster[1])) return false;
        var cp = char.ConvertToUtf32(cluster[0], cluster[1]);
        return cp >= 0x1F1E6 && cp <= 0x1F1FF;
    }

    private static bool IsSkinToneModifier(string cluster)
    {
        // Skin tone modifiers are U+1F3FB to U+1F3FF, each a surrogate pair
        if (cluster.Length < 2) return false;
        if (!char.IsHighSurrogate(cluster[0]) || !char.IsLowSurrogate(cluster[1])) return false;
        var cp = char.ConvertToUtf32(cluster[0], cluster[1]);
        return cp >= 0x1F3FB && cp <= 0x1F3FF;
    }

    private static bool ContainsSurrogatePairEmoji(string cluster)
    {
        for (var i = 0; i < cluster.Length - 1; i++)
        {
            if (char.IsHighSurrogate(cluster[i]) && char.IsLowSurrogate(cluster[i + 1]))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Estimates the terminal display width of a grapheme cluster using
    /// wcwidth tables (<see cref="UnicodeWidth"/>), plus cluster-level rules:
    /// - Chars that need escaping: width of their escape representation
    /// - ZWJ sequences (family emoji): width of the first glyph only
    /// - VS16 after a narrow char: upgrades it to 2 columns
    /// - Skin tone modifiers: compose into the preceding emoji
    /// </summary>
    internal static int ClusterDisplayWidth(string cluster) =>
        ClusterDisplayWidth(cluster, escapeStyleOverride: null);

    internal static int ClusterDisplayWidth(string cluster, EscapeStyle? escapeStyleOverride)
    {
        var width = 0;
        var lastMeasuredCodepoint = -1; // last codepoint that occupied columns (for VS16/skin tone composition)

        for (var i = 0; i < cluster.Length; i++)
        {
            int codepoint;
            if (char.IsHighSurrogate(cluster[i]) && i + 1 < cluster.Length && char.IsLowSurrogate(cluster[i + 1]))
            {
                codepoint = char.ConvertToUtf32(cluster[i], cluster[i + 1]);
                i++;
            }
            else
            {
                codepoint = cluster[i];
            }

            // ZWJ: the remaining codepoints compose into the preceding glyph (family emoji etc.)
            if (codepoint == 0x200D)
                break;

            // VS16 requests emoji presentation, upgrading a narrow char to wide
            if (codepoint == 0xFE0F)
            {
                if (lastMeasuredCodepoint >= 0 && UnicodeWidth.IsVs16NarrowToWide(lastMeasuredCodepoint))
                {
                    width += 1;
                    lastMeasuredCodepoint = -1;
                }
                continue;
            }

            // Skin tone modifiers compose into the preceding emoji glyph
            if (codepoint is >= 0x1F3FB and <= 0x1F3FF && lastMeasuredCodepoint >= 0)
                continue;

            // Escaped chars are displayed as their escape text (e.g. "\n", "<LF>")
            if (codepoint <= 0xFFFF && ((char)codepoint).NeedsEscaping())
            {
                width += ((char)codepoint).ToSafeString(escapeStyleOverride).Length;
                lastMeasuredCodepoint = -1;
                continue;
            }

            // C0/C1 controls (-1) always take the escape path above, so w is 0, 1 or 2 here
            var w = UnicodeWidth.GetWidth(codepoint);
            if (w > 0)
            {
                width += w;
                lastMeasuredCodepoint = codepoint;
            }
        }

        return width;
    }

    /// <summary>
    /// Returns true when a cluster is either visually invisible, or likely to be
    /// rendered with a width that doesn't match our estimate — so the marker line
    /// can't be trusted and the codepoint hint should be shown instead.
    /// Triggers for: combining marks, formatting chars (incl. ZWJ, VS16), regional
    /// indicators (flag emoji — width varies by font support), and RTL chars
    /// (terminals reorder bidi runs, shifting markers off the intended glyph).
    /// </summary>
    internal static bool IsClusterVisuallyAmbiguous(string cluster)
    {
        for (var i = 0; i < cluster.Length; i++)
        {
            var category = char.GetUnicodeCategory(cluster, i);
            if (category is UnicodeCategory.NonSpacingMark
                or UnicodeCategory.SpacingCombiningMark
                or UnicodeCategory.EnclosingMark
                or UnicodeCategory.Format)
                return true;

            if (char.IsHighSurrogate(cluster[i]) && i + 1 < cluster.Length && char.IsLowSurrogate(cluster[i + 1]))
            {
                var cp = char.ConvertToUtf32(cluster[i], cluster[i + 1]);
                if (cp >= 0x1F1E6 && cp <= 0x1F1FF) // regional indicators (flag emoji)
                    return true;
                i++;
                continue;
            }

            if (IsRtlChar(cluster[i]))
                return true;
        }
        return false;
    }

    private static bool IsRtlChar(char c)
    {
        // Hebrew, Arabic, Syriac, Thaana, NKo, and Arabic presentation forms.
        // Terminals reorder bidi runs visually, so markers placed by logical
        // position won't sit over the intended glyph.
        return c >= '֐' && c <= '׿'    // Hebrew
            || c >= '؀' && c <= 'ۿ'    // Arabic
            || c >= '܀' && c <= 'ݏ'    // Syriac
            || c >= 'ݐ' && c <= 'ݿ'    // Arabic Supplement
            || c >= 'ހ' && c <= '޿'    // Thaana
            || c >= '߀' && c <= '߿'    // NKo
            || c >= 'ࡠ' && c <= '࡯'    // Syriac Supplement
            || c >= 'ࢠ' && c <= 'ࣿ'    // Arabic Extended-A
            || c >= 'יִ' && c <= 'ﭏ'    // Hebrew Presentation Forms
            || c >= 'ﭐ' && c <= '﷿'    // Arabic Presentation Forms-A
            || c >= 'ﹰ' && c <= '﻿';   // Arabic Presentation Forms-B
    }

    /// <summary>
    /// Formats a list of grapheme clusters as their constituent codepoints for hint display.
    /// </summary>
    internal static string FormatClusterCodepoints(List<string> clusters)
    {
        var sb = new StringBuilder();
        for (var c = 0; c < clusters.Count; c++)
        {
            if (c > 0) sb.Append(", ");
            var cluster = clusters[c];
            var first = true;
            for (var i = 0; i < cluster.Length; i++)
            {
                if (!first) sb.Append(' ');
                first = false;
                if (char.IsHighSurrogate(cluster[i]) && i + 1 < cluster.Length && char.IsLowSurrogate(cluster[i + 1]))
                {
                    var cp = char.ConvertToUtf32(cluster[i], cluster[i + 1]);
                    sb.Append($"U+{cp:X4}");
                    i++; // skip low surrogate
                }
                else
                {
                    sb.Append($"U+{(int)cluster[i]:X4}");
                }
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Compares two grapheme clusters for equality, respecting case sensitivity.
    /// </summary>
    internal static bool ClustersEqual(string a, string b, Case caseSensitivity)
    {
        if (caseSensitivity == Case.Insensitive)
            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase) == 0;
        return string.Equals(a, b, StringComparison.Ordinal);
    }

    /// <summary>
    /// Finds the display-column offset of the first cluster that differs between two strings.
    /// For BMP-only text (the common case), uses lazy enumeration to avoid materializing full
    /// cluster arrays. Falls back to full array approach when surrogates are present (emoji).
    /// Returns -1 if strings are equal.
    /// </summary>
    internal static int FindFirstClusterDifference(string a, string b, Case caseSensitivity)
    {
        // If either string has surrogates, fall back to array approach for correct emoji merging
        if (ContainsAnySurrogatePairs(a) || ContainsAnySurrogatePairs(b))
        {
            return FindFirstClusterDifferenceViaArrays(a, b, caseSensitivity);
        }

        // Fast path: BMP-only text — enumerate lazily, stop at first difference
        var enumA = StringInfo.GetTextElementEnumerator(a);
        var enumB = StringInfo.GetTextElementEnumerator(b);

        var displayOffset = 0;
        while (true)
        {
            var hasA = enumA.MoveNext();
            var hasB = enumB.MoveNext();

            if (!hasA && !hasB) return -1;
            if (!hasA || !hasB) return displayOffset;

            var clusterA = enumA.GetTextElement();
            var clusterB = enumB.GetTextElement();

            if (!ClustersEqual(clusterA, clusterB, caseSensitivity))
                return displayOffset;

            displayOffset += ClusterDisplayWidth(clusterA);
        }
    }

    private static int FindFirstClusterDifferenceViaArrays(string a, string b, Case caseSensitivity)
    {
        var aClusters = GetGraphemeClusters(a);
        var bClusters = GetGraphemeClusters(b);

        var minLen = Math.Min(aClusters.Length, bClusters.Length);
        var displayOffset = 0;
        for (var i = 0; i < minLen; i++)
        {
            if (!ClustersEqual(aClusters[i], bClusters[i], caseSensitivity))
                return displayOffset;
            displayOffset += ClusterDisplayWidth(aClusters[i]);
        }
        if (aClusters.Length != bClusters.Length)
            return displayOffset;
        return -1;
    }
}
