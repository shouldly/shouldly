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

    [Fact]
    public void EscapesControlCharactersInTheDifferenceOfAMultiLineString()
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            "x\u0007\na\u001b[4Pb\ny".ShouldBe("x\u0007\na\u001b[5Pb\ny")).Message;

        message.ShouldContain(@"x\a");
        message.ShouldContain(@"Expected: a\u001B[5Pb");
        message.ShouldContain(@"Actual:   a\u001B[4Pb");
        message.ShouldNotContain("\u0007");
        message.ShouldNotContain("\u001b");
    }

    [Theory]
    [InlineData("a\nb\u001b[4P", "a\nb\\u001B[4P")]
    [InlineData("a\r\nb\rc", "a\nb\\rc")]
    public void EscapesControlCharactersInTheMessageOfAThrownException(string exceptionMessage, string shown)
    {
        var exception = new InvalidOperationException(exceptionMessage);
        Action action = () => throw exception;
        shown = shown.Replace("\n", Environment.NewLine);

        Should.Throw<ShouldAssertException>(() => Should.NotThrow(action))
            .Message.ShouldContain($"\"{shown}\"");
        Should.Throw<ShouldAssertException>(() => Should.NotThrow<InvalidOperationException>(action))
            .Message.ShouldContain($"\"{shown}\"");
        Should.Throw<ShouldAssertException>(() => Should.NotThrow<SystemException>(action))
            .Message.ShouldContain($"\"{shown}\"");
        Should.Throw<ShouldAssertException>(() => Should.Throw<ArgumentException>(action))
            .Message.ShouldContain($"\"{shown}\"");
    }

    [Fact]
    public void EscapesControlCharactersInTheMessageOfAnExceptionFromAMember()
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            new ThrowingMember().ShouldBeEquivalentTo(new ThrowingMember())).Message;

        message.ShouldContain(@"System.InvalidOperationException: \u001B[4P");
        message.ShouldNotContain("\u001b");
    }

    [Theory]
    [InlineData("\a", @"\a", "␇", @"\a")]
    [InlineData("a\r\nb", "a\nb", "a␍\nb", "a\nb")]
    public void MembersThatThrowDifferentMessagesAreShownDifferently(
        string actual, string expected, string shownActual, string shownExpected)
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            new ThrowingMember(actual).ShouldBeEquivalentTo(new ThrowingMember(expected))).Message;

        message.Replace("\r\n", "\n").ShouldContain(
            $"""
                 Reading member threw on expected
             System.InvalidOperationException: {shownExpected}
                 and on actual
             System.InvalidOperationException: {shownActual}
             """.Replace("\r\n", "\n"));
    }

    private class ThrowingMember(string message = "\u001b[4P")
    {
        public int Value => throw new InvalidOperationException(message);
    }
}
