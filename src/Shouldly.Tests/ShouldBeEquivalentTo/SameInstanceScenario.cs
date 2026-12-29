namespace Shouldly.Tests.ShouldBeEquivalentTo;

// Shouldly.SourceGeneration.Tests runs these with reflection off. The services are made out of the generator's sight, as
// a mocking library would, so their type has no shape there.
public class SameInstanceScenario
{
    [Fact]
    public void ShouldPassForAnObjectComparedWithItself()
    {
        var service = Make("a");

        service.ShouldBeEquivalentTo(service);
    }

    [Fact]
    public void ShouldPassForTheSameInstanceInAMember()
    {
        var service = Make("a");

        new { Name = "x", Service = service }.ShouldBeEquivalentTo(new { Name = "x", Service = service });
    }

    [Fact]
    public void ShouldPassForTheSameInstancesInACollection()
    {
        object first = Make("a"), second = Make("b");

        new List<object> { first, second }.ShouldBeEquivalentTo(new List<object> { first, second });
        new Dictionary<string, object> { ["a"] = first, ["b"] = second }
            .ShouldBeEquivalentTo(new Dictionary<string, object> { ["b"] = second, ["a"] = first });
    }

    [Fact]
    public void ShouldPassForTheSameInstancesInAnotherOrder()
    {
        object first = Make("a"), second = Make("b");

        new List<object> { first, second }.ShouldBeEquivalentTo(new List<object> { second, first }, new EquivalencyOptions { IgnoreOrder = true });
        new HashSet<object> { first, second }.ShouldBeEquivalentTo(new HashSet<object> { second, first });
        new Dictionary<object, int> { [first] = 1, [second] = 2 }
            .ShouldBeEquivalentTo(new Dictionary<object, int> { [second] = 2, [first] = 1 });
    }

    private static object Make(string name) => new Service(name);

    private sealed class Service(string name)
    {
        public string Name { get; } = name;
    }
}
