namespace Shouldly.Tests.ShouldBeEquivalentTo;

/// <summary>
/// A name with dots in <see cref="EquivalencyOptions.MembersToIgnore"/> leaves out a member in one place only (#1559).
/// </summary>
public class IgnoredPathScenario
{
    [Fact]
    public void LeavesTheMemberOutInThatPlaceOnly()
    {
        var actual = new { Id = 1, Profile = new { Id = 2, Name = "a" }, Address = new { Id = 3 } };

        actual.ShouldBeEquivalentTo(new { Id = 1, Profile = new { Id = 9, Name = "a" }, Address = new { Id = 3 } }, Ignoring("Profile.Id"));

        ShouldDifferAt("Id", () => actual.ShouldBeEquivalentTo(
            new { Id = 9, Profile = new { Id = 2, Name = "a" }, Address = new { Id = 3 } }, Ignoring("Profile.Id")));
        ShouldDifferAt("Address", () => actual.ShouldBeEquivalentTo(
            new { Id = 1, Profile = new { Id = 2, Name = "a" }, Address = new { Id = 9 } }, Ignoring("Profile.Id")));
        ShouldDifferAt("Name", () => actual.ShouldBeEquivalentTo(
            new { Id = 1, Profile = new { Id = 9, Name = "b" }, Address = new { Id = 3 } }, Ignoring("Profile.Id")));
    }

    [Fact]
    public void StartsAtTheValueUnderTest()
    {
        var actual = new { Customer = new { Profile = new { Id = 1, Name = "a" } } };
        var expected = new { Customer = new { Profile = new { Id = 2, Name = "a" } } };

        actual.ShouldBeEquivalentTo(expected, Ignoring("Customer.Profile.Id"));
        ShouldDifferAt("Id", () => actual.ShouldBeEquivalentTo(expected, Ignoring("Profile.Id")));
    }

    [Fact]
    public void TakesSeveralPathsAndNames()
    {
        var actual = new { Version = 1, From = new { Id = 1, Zip = "1", City = "a", Version = 1 }, To = new { Id = 1, Zip = "1", Version = 1 } };
        var expected = new { Version = 2, From = new { Id = 2, Zip = "2", City = "a", Version = 2 }, To = new { Id = 1, Zip = "2", Version = 2 } };

        actual.ShouldBeEquivalentTo(expected, Ignoring("Version", "From.Id", "From.Zip", "To.Zip"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GoesThroughCollections(bool ignoreOrder)
    {
        var options = Ignoring("Orders.Lines.Id");
        options.IgnoreOrder = ignoreOrder;
        static Customer Customer(int orderId, int lineId, string product) =>
            new() { Orders = [new() { Id = orderId, Lines = [new() { Id = lineId, Product = product }] }] };

        Customer(1, 1, "tea").ShouldBeEquivalentTo(Customer(1, 2, "tea"), options);

        Should.Throw<ShouldAssertException>(() => Customer(1, 1, "tea").ShouldBeEquivalentTo(Customer(2, 1, "tea"), options));
        Should.Throw<ShouldAssertException>(() => Customer(1, 1, "tea").ShouldBeEquivalentTo(Customer(1, 1, "milk"), options));
    }

    [Fact]
    public void StartsAtTheItemsOfACollection()
    {
        var actual = new[] { new { Id = 1, Address = new { Id = 1, City = "a" } } };

        actual.ShouldBeEquivalentTo(new[] { new { Id = 1, Address = new { Id = 2, City = "a" } } }, Ignoring("Address.Id"));
        Should.Throw<ShouldAssertException>(() =>
            actual.ShouldBeEquivalentTo(new[] { new { Id = 2, Address = new { Id = 1, City = "a" } } }, Ignoring("Address.Id")));
    }

    [Fact]
    public void GoesThroughDictionariesAndSets()
    {
        static Shop Shop(int id, string product) => new()
        {
            Stock = { ["tea"] = new() { Id = id, Product = product } },
            Tags = { new() { Id = id, Product = product } }
        };

        Shop(1, "a").ShouldBeEquivalentTo(Shop(2, "a"), Ignoring("Stock.Id", "Tags.Id"));
        Should.Throw<ShouldAssertException>(() => Shop(1, "a").ShouldBeEquivalentTo(Shop(2, "a"), Ignoring("Stock.Id")));
        Should.Throw<ShouldAssertException>(() => Shop(1, "a").ShouldBeEquivalentTo(Shop(2, "a"), Ignoring("Tags.Id")));
        Should.Throw<ShouldAssertException>(() => Shop(1, "a").ShouldBeEquivalentTo(Shop(1, "b"), Ignoring("Stock.Id", "Tags.Id")));
    }

    // Two objects are compared once, however many ways lead to them, unless a path leaves something out in one of them.
    [Theory]
    [InlineData("First.Id", "Second")]
    [InlineData("Second.Id", "First")]
    public void StillComparesAnObjectThatIsAlsoElsewhere(string path, string differsAt)
    {
        var (actual, expected) = (new Node { Id = 1 }, new Node { Id = 2 });

        ShouldDifferAt(differsAt, () =>
            new { First = actual, Second = actual }.ShouldBeEquivalentTo(new { First = expected, Second = expected }, Ignoring(path)));
    }

    [Fact]
    public void StillComparesAnObjectThatLeadsBackToItself()
    {
        static Node Loop(int id)
        {
            var node = new Node { Id = id };
            node.Next = node;
            return node;
        }

        new { Node = Loop(1) }.ShouldBeEquivalentTo(new { Node = Loop(1) }, Ignoring("Node.Id"));
        ShouldDifferAt("Next", () =>
            new { Node = Loop(1) }.ShouldBeEquivalentTo(new { Node = Loop(2) }, Ignoring("Node.Id")));
    }

    [Fact]
    public void ReachesInsideAStruct()
    {
        new { Point = new Point(1, 2) }.ShouldBeEquivalentTo(new { Point = new Point(1, 3) }, Ignoring("Point.Y"));
        ShouldDifferAt("X", () =>
            new { Point = new Point(1, 2) }.ShouldBeEquivalentTo(new { Point = new Point(2, 2) }, Ignoring("Point.Y")));
    }

    [Fact]
    public void FailsWhenNothingIsLeftToCompare() =>
        Should.Throw<ShouldAssertException>(() =>
                new { Profile = new { Id = 1 } }.ShouldBeEquivalentTo(new { Profile = new { Id = 2 } }, Ignoring("Profile.Id")))
            .Message.ShouldContain("Found no public members to compare on");

    private static EquivalencyOptions Ignoring(params string[] members)
    {
        var options = new EquivalencyOptions();
        foreach (var member in members)
            options.MembersToIgnore.Add(member);
        return options;
    }

    // The path is one member to a line, and there is a single difference.
    private static void ShouldDifferAt(string member, Action assertion)
    {
        var message = Should.Throw<ShouldAssertException>(assertion).Message;
        message.ShouldContain("Comparing object equivalence, at path:");
        message.Split('\n').ShouldContain(line => line.StartsWith("    ", StringComparison.Ordinal) && line.Trim().Split(' ')[0] == member);
    }

    public class Customer
    {
        public Order[] Orders { get; set; } = [];
    }

    public class Order
    {
        public int Id { get; set; }
        public Line[] Lines { get; set; } = [];
    }

    public class Line
    {
        public int Id { get; set; }
        public string? Product { get; set; }
    }

    public class Shop
    {
        public Dictionary<string, Line> Stock { get; } = [];
        public HashSet<Line> Tags { get; } = [];
    }

    public class Node
    {
        public int Id { get; set; }
        public Node? Next { get; set; }
    }

    public readonly struct Point(int x, int y)
    {
        public int X { get; } = x;
        public int Y { get; } = y;
    }
}
