namespace Shouldly.Tests.ShouldAllBeEqual;

public class LongEnumerableScenario
{
    [Fact]
    public void ManyDistinctValuesScenarioShouldFail()
    {
        // The values listed are capped like any enumerable in a message.
        var actual = new[] { 1, 2, 2, 3, 4, 5 };

        using (MaxEnumerableItemsScope.Of(3))
        {
            Verify.ShouldFail(() => actual.ShouldAllBeEqual());
        }
    }
}
