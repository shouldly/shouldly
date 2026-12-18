namespace Shouldly.Tests.Strings;

public class ShouldContainAll
{
    [Fact]
    public void ShouldPassWhenAllValuesPresent()
    {
        "my name is slim shady".ShouldContainAll(["name", "slim", "shady"]);
    }

    [Fact]
    public void ShouldFailWhenAnyValueMissing()
    {
        var target = "my name is slim shady";
        Verify.ShouldFail(() =>
            target.ShouldContainAll(["name", "slim", "eminem"]));
    }

    [Fact]
    public void CaseSensitiveShouldFailIfCaseDoesNotMatch()
    {
        var target = "Hello World";
        Verify.ShouldFail(() =>
            target.ShouldContainAll(["hello"], Case.Sensitive));
    }

    [Fact]
    public void CaseInsensitiveShouldPassIfCaseDoesNotMatch()
    {
        "Hello World".ShouldContainAll(["hello"], Case.Insensitive);
    }

    [Fact]
    public void ShouldIncludeCustomMessageWhenProvided()
    {
        var target = "my name is slim shady";
        Verify.ShouldFail(() =>
            target.ShouldContainAll(["name", "slim", "eminem"], Case.Insensitive, "Custom error message"));
    }

    [Fact]
    public void NullActualShouldFail()
    {
        string? target = null;
        Verify.ShouldFail(() =>
            target.ShouldContainAll(["a"]));
    }

    [Fact]
    public void ActualIsNotNullAfterAssertion()
    {
        var target = MaybeNull("Cheese");
        target.ShouldContainAll(["e"]);
        target.Length.ShouldBe(6);
    }

    private static string? MaybeNull(string? value) => value;
}
