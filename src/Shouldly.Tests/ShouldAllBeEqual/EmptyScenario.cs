namespace Shouldly.Tests.ShouldAllBeEqual;

public class EmptyScenario
{
    [Fact]
    public void EmptyScenarioShouldFail()
    {
        // An empty collection has no element to return.
        var emptyCollection = new List<int>();
        Verify.ShouldFail(() =>
            emptyCollection.ShouldAllBeEqual("Some additional context"));
    }
}
