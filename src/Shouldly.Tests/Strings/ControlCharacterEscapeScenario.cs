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
}
