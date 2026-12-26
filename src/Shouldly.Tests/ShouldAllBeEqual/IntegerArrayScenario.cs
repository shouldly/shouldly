namespace Shouldly.Tests.ShouldAllBeEqual;

public class IntegerArrayScenario
{
    [Fact]
    public void IntegerArrayScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
            new[] { 1, 2, 2 }.ShouldAllBeEqual("Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        new[] { 3, 3, 3 }.ShouldAllBeEqual().ShouldBe(3);
    }

    [Fact]
    public void ASingleItemShouldPass()
    {
        new[] { 3 }.ShouldAllBeEqual().ShouldBe(3);
    }
}
