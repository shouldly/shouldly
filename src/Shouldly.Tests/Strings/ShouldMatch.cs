namespace Shouldly.Tests.Strings;

public class ShouldMatch
{
    [Fact]
    public void ShouldMatchShouldFail()
    {
        Verify.ShouldFail(() =>
            "Cheese".ShouldMatch(@"\d+", "Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        "Cheese".ShouldMatch("C.e{2}s[e]");
    }

    [Fact]
    public void NullActualShouldFail()
    {
        string? target = null;
        Verify.ShouldFail(() =>
            target.ShouldMatch("a"));
    }

    [Fact]
    public void ActualIsNotNullAfterAssertion()
    {
        var target = MaybeNull("Cheese");
        target.ShouldMatch("e");
        target.Length.ShouldBe(6);
    }

    private static string? MaybeNull(string? value) => value;
}