namespace Shouldly.Tests.ShouldNotBe;

public class StringOptionsScenario
{
    [Fact]
    public void IgnoreCaseShouldFail()
    {
        const string greeting = "Hello";
        Verify.ShouldFail(() =>
            greeting.ShouldNotBe("hello", StringCompareShould.IgnoreCase, "Some additional context"));
    }

    [Fact]
    public void IgnoreLineEndingsShouldFail()
    {
        const string text = "a\r\nb";
        Verify.ShouldFail(() =>
            text.ShouldNotBe("a\nb", StringCompareShould.IgnoreLineEndings, "Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        "Hello".ShouldNotBe("hello");
        "Hello".ShouldNotBe("world", StringCompareShould.IgnoreCase);
        "a\r\nb".ShouldNotBe("a\nb");
        "a\r\nb".ShouldNotBe("a\nc", StringCompareShould.IgnoreLineEndings);
        "Hello\r\nWorld".ShouldNotBe("other\nworld", StringCompareShould.IgnoreCase | StringCompareShould.IgnoreLineEndings);
    }
}
