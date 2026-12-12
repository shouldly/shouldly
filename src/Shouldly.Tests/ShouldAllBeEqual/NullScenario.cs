namespace Shouldly.Tests.ShouldAllBeEqual;

public class NullScenario
{
    [Fact]
    public void NullScenarioShouldFail()
    {
        string[]? nullableCollection = null;
        Verify.ShouldFail(() =>
            nullableCollection.ShouldAllBeEqual("Some additional context"));
    }

    [Fact]
    public void NullElementScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
            new[] { "Homer", null, null }.ShouldAllBeEqual("Some additional context"));
    }

    [Fact]
    public void NullElementScenarioShouldFailWhenUsingComparer()
    {
        Verify.ShouldFail(() =>
            new[] { "Homer", null, null }.ShouldAllBeEqual(StringComparer.Ordinal, "Some additional context"));
    }

    [Fact]
    public void NullElementsShouldPass()
    {
        new string?[] { null, null }.ShouldAllBeEqual().ShouldBeNull();
    }
}
