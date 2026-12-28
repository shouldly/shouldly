namespace Shouldly;

/// <summary>
/// Formats a set of assertion failure messages into the numbered "Error N" block layout
/// used by ShouldSatisfy (and its obsolete ShouldSatisfyAllConditions alias, which delegates
/// into it). Each error is followed by a blank line and the block is terminated with a closing
/// divider; dividers are a fixed width so they align in monospaced output regardless of the
/// error number.
/// </summary>
internal static class AssertionErrorFormatter
{
    private const int DividerWidth = 41;

    /// <summary>
    /// Builds the "Error N" blocks for the supplied failure messages.
    /// </summary>
    internal static string FormatErrors(IEnumerable<string?> errorMessages)
    {
        var sb = new StringBuilder();
        var errorCount = 1;
        foreach (var message in errorMessages)
        {
            sb.AppendMessageLine(Divider($"Error {errorCount}"));
            // Keep each message's own line endings. Splitting on LF leaves any preceding CR in place.
            var lines = (message ?? string.Empty).Split('\n');
            var paddedLines = lines.Select(line => line is "" or "\r" ? line : "    " + line);
            sb.AppendMessageLine(string.Join("\n", [.. paddedLines]));
            sb.AppendMessageLine();
            errorCount++;
        }

        sb.AppendMessageLine(Divider());

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// Builds a divider line of a fixed width so the error headers and the closing divider
    /// always align in monospaced output, regardless of the error number.
    /// </summary>
    private static string Divider(string? label = null)
    {
        if (string.IsNullOrEmpty(label))
            return new string('-', DividerWidth);

        var text = $" {label} ";
        var dashes = Math.Max(DividerWidth - text.Length, 2);
        var left = dashes / 2;
        return new string('-', left) + text + new string('-', dashes - left);
    }
}
