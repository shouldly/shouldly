namespace Shouldly.Tests.ShouldAllBeEqual;

/// <summary>
/// Without a comparer, <c>ShouldAllBeEqual</c> compares elements the way <c>ShouldBe</c> compares values, rather than
/// through <c>GetHashCode</c>.
/// </summary>
[Collection(GlobalConfigCollection.Name)]
public class ShouldBeEqualityScenario
{
    [Fact]
    public void EquatableElements()
    {
        new List<EquatableOnly> { new(1), new(1) }.ShouldAllBeEqual();
        Should.Throw<ShouldAssertException>(() => new List<EquatableOnly> { new(1), new(2) }.ShouldAllBeEqual());
    }

    [Fact]
    public void CrossTypeNumerics() =>
        new object[] { 1, 1L }.ShouldAllBeEqual();

    [Fact]
    public void CollectionElementsAreComparedStructurally()
    {
        new List<int[]> { new[] { 1 }, new[] { 1 } }.ShouldAllBeEqual();
        Should.Throw<ShouldAssertException>(() => new List<int[]> { new[] { 1 }, new[] { 2 } }.ShouldAllBeEqual());
    }

    [Fact]
    public void FloatingPointHonoursTheDefaultTolerance()
    {
        Should.Throw<ShouldAssertException>(() => new[] { 0.1 + 0.2, 0.3 }.ShouldAllBeEqual());

        ShouldlyConfiguration.DefaultFloatingPointTolerance = 1e-9;
        try
        {
            new[] { 0.1 + 0.2, 0.3 }.ShouldAllBeEqual();
        }
        finally
        {
            ShouldlyConfiguration.DefaultFloatingPointTolerance = 0.0;
        }
    }

    [Fact]
    public void EveryElementEqualToTheFirstShouldPass()
    {
        // Tolerance isn't transitive: 0.75 and -0.75 each equal 0, the first, though they don't equal each other.
        ShouldlyConfiguration.DefaultFloatingPointTolerance = 1;
        try
        {
            new[] { 0d, 0.75d, -0.75d }.ShouldAllBeEqual().ShouldBe(0d);
        }
        finally
        {
            ShouldlyConfiguration.DefaultFloatingPointTolerance = 0.0;
        }
    }

    [Fact]
    public void NonTransitiveToleranceScenarioShouldFail()
    {
        // Tolerance isn't transitive: 0.75 and -0.75 each equal 0, so they are counted under it, though they don't
        // equal each other.
        ShouldlyConfiguration.DefaultFloatingPointTolerance = 1;
        try
        {
            Verify.ShouldFail(() =>
                new[] { 0d, 0.75d, -0.75d, 3d }.ShouldAllBeEqual("Some additional context"));
        }
        finally
        {
            ShouldlyConfiguration.DefaultFloatingPointTolerance = 0.0;
        }
    }

    [Fact]
    public void EquatableElementScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
            new List<EquatableOnly> { new(1), new(2), new(1), new(3), new(2), new(1) }
                .ShouldAllBeEqual("Some additional context"));
    }
}
