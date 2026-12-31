using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Shouldly.Tests.Strings;

[ShouldlyMethods]
public static class Verify
{
    private static readonly Regex MatchGetHashCode = new(@"\(-?\d{6,10}\)");

    public static void ShouldFail(Action action, Func<string, string>? messageScrubber = null,
        [CallerMemberName] string testMethodName = "",
        [CallerFilePath] string sourceFilePath = "")
    {
        Func<string, string> scrub = messageScrubber != null
            ? v => MatchGetHashCode.Replace(messageScrubber(v), "(000000)")
            : v => MatchGetHashCode.Replace(v, "(000000)");

        var message = scrub(MessageOf(action));

        message.ShouldMatchApproved(c => c.NoDiff(), testMethodName: testMethodName, sourceFilePath: sourceFilePath);
    }

    public static void ShouldFail(Action action, string errorMessage, Func<string, string>? messageScrubber = null)
    {
        Func<string, string> scrub = messageScrubber != null
            ? v => MatchGetHashCode.Replace(messageScrubber(v), "(000000)")
            : v => MatchGetHashCode.Replace(v, "(000000)");

        var actual = scrub(MessageOf(action));
        actual.ShouldBe(errorMessage, StringCompareShould.IgnoreLineEndings);
    }

    /// <summary>
    /// Checks that every line of a failure message ends in <see cref="Environment.NewLine"/> (#1547).
    /// </summary>
    public static void ShouldEndEveryLineAlike(string message)
    {
        var withoutLineEndings = message.Replace(Environment.NewLine, "");
        (withoutLineEndings.Contains('\r') || withoutLineEndings.Contains('\n'))
            .ShouldBeFalse("A failure message should end every line in Environment.NewLine:\n" +
                           message.Replace("\r", "\\r").Replace("\n", "\\n\n"));
    }

    // The comparisons above ignore line endings, so a message that mixes them has to be caught here.
    private static string MessageOf(Action action)
    {
        var message = Should.Throw<ShouldAssertException>(action).Message;
        ShouldEndEveryLineAlike(message);
        return message;
    }
}
