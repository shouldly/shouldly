namespace Shouldly.Tests.Strings;

public class ControlCharacterEscapeScenario
{
    [Fact]
    public void EscapesControlCharactersWithoutAStraySemicolon()
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            "a\u001b[4Pb".ShouldBe("a\u001b[5Pb")).Message;

        message.ShouldContain(@"\u001B");
        message.ShouldNotContain(@"\u001B;");
        message.ShouldNotContain("\u001b");

        // The "should be" and "but was" lines must escape the character too, not print it raw.
        message.ShouldContain("\"a\\u001B[5Pb\"");
        message.ShouldContain("\"a\\u001B[4Pb\"");
    }

    [Fact]
    public void KeepsLineFeedsWhenEscapingAMultiLineString()
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            "one\r\n\u001b[4Ptwo\nthree".ShouldStartWith("four\n\tfive")).Message
            .Replace(Environment.NewLine, "\n");

        message.ShouldContain("\"one\\r\n\\u001B[4Ptwo\nthree\"");
        message.ShouldContain("\"four\n\\tfive\"");
        message.ShouldNotContain("\u001b");
    }

    [Fact]
    public void EscapesAControlCharacterShownAsAChar()
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            '\u001b'.ShouldBe('\n')).Message;

        message.ShouldContain(@"\u001B");
        message.ShouldContain(@"\n");
        message.ShouldNotContain("\u001b");
    }

    [Fact]
    public void EscapesControlCharactersInACollectionOfChars()
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            new[] { 'a', '\u001b' }.ShouldBe(new[] { 'a', '\t' })).Message;

        message.ShouldContain(@"[a, \t]");
        message.ShouldContain(@"[a, \u001B]");
        message.ShouldContain(@"[a, *\u001B*]");
        message.ShouldNotContain("\u001b");
    }
}
