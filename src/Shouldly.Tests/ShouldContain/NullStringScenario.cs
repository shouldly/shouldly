namespace Shouldly.Tests.ShouldContain;

public class NullStringScenario
{
    [Fact]
    public void NullStringScenarioShouldFail()
    {
        string? actual = null;

        Verify.ShouldFail(() =>
            actual.ShouldContain("legendary"));
    }

    [Fact]
    public void NullStringShouldNotContainShouldPass()
    {
        string? actual = null;

        actual.ShouldNotContain("legendary");
    }

    [Fact]
    public void ActualIsNotNullAfterShouldContain()
    {
        var actual = MaybeNull("legendary");

        actual.ShouldContain("legend");
        actual.Length.ShouldBe(9);
    }

    private static string? MaybeNull(string? value) => value;
}
