namespace Shouldly.Tests.ShouldAllBeEqual;

public class StringArrayScenario
{
    [Fact]
    public void StringArrayScenarioShouldFail()
    {
        // Each value is listed once, in the order first found, with how often it occurred.
        Verify.ShouldFail(() =>
            new[] { "Homer", "Marge", "Homer", "Bart", "Homer" }.ShouldAllBeEqual("Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        new[] { "Homer", "Homer" }.ShouldAllBeEqual().ShouldBe("Homer");
    }
}
