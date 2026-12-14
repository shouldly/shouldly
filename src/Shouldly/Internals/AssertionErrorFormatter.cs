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
    internal static string FormatErrors(IEnumerable<string?> errorMessages) =>
        FormatErrors(errorMessages.Select((message, index) => ($"Error {index + 1}", message)));

    /// <summary>
    /// Builds a block for each of the supplied failure messages, headed by its label, ending with <c>...</c> when more failures were left out.
    /// </summary>
    internal static string FormatErrors(IEnumerable<(string Label, string? Message)> errors, bool truncated = false)
    {
        var sb = new StringBuilder();
        foreach (var (label, message) in errors)
        {
            sb.AppendLine(Divider(label));
            var lines = (message ?? string.Empty).Replace("\r\n", "\n").Split('\n');
            var paddedLines = lines.Select(l => string.IsNullOrEmpty(l) ? l : "    " + l);
            sb.AppendLine(string.Join(Environment.NewLine, [.. paddedLines]));
            sb.AppendLine();
        }

        if (truncated)
        {
            sb.AppendLine(StringHelpers.EnumerableTruncationMarker);
            sb.AppendLine();
        }

        sb.AppendLine(Divider());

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
