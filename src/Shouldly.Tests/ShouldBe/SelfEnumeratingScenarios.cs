using System.Collections;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// A type that enumerates its own kind, such as a tree node its children. Walked, two of them only ever reach leaves
/// that enumerate nothing, so any two trees of one shape would be equal (issue #1533). They are compared by their own
/// equality instead.
/// </summary>
public class SelfEnumeratingScenarios
{
    [Fact]
    public void ComparedByTheTypesOwnEquality()
    {
        new Section("a").ShouldBe(new Section("a"));
        new Section("a", new Section("b")).ShouldBe(new Section("a", new Section("b")));
        new Section("a").ShouldNotBe(new Section("b"));
        ((object)new Section("a")).ShouldBe(new Section("a"));

        Should.Throw<ShouldAssertException>(() => new Section("a").ShouldBe(new Section("b")));
        Should.Throw<ShouldAssertException>(() => ((object)new Section("a")).ShouldBe(new Section("b")));
        Should.Throw<ShouldAssertException>(() => new Section("a").ShouldNotBe(new Section("a")));
        Should.Throw<ShouldAssertException>(() => new Section("a", new Section("x")).ShouldBe(new Section("b", new Section("x"))));
    }

    [Fact]
    public void ComparedByTheTypesOwnEqualityWhereverTheySit()
    {
        new[] { new Section("a") }.ShouldContain(new Section("a"));
        new[] { new Section("a") }.ShouldNotContain(new Section("b"));
        new[] { new Section("a") }.ShouldBe([new Section("a")]);
        new Dictionary<string, Section> { ["k"] = new("a") }.ShouldContainKeyAndValue("k", new Section("a"));
        (1, new Section("a")).ShouldBe((1, new Section("a")));

        Should.Throw<ShouldAssertException>(() => new[] { new Section("a") }.ShouldContain(new Section("b")));
        Should.Throw<ShouldAssertException>(() => new[] { new Section("a") }.ShouldBe([new Section("b")]));
        Should.Throw<ShouldAssertException>(() => new Dictionary<string, Section> { ["k"] = new("a") }.ShouldContainKeyAndValue("k", new Section("b")));
        Should.Throw<ShouldAssertException>(() => new Section("a").ShouldBeOneOf(new[] { new Section("b") }));
        Should.Throw<ShouldAssertException>(() => (1, new Section("a")).ShouldBe((1, new Section("b"))));
    }

    [Fact]
    public void ComparedByReferenceWhenTheTypeDefinesNoEquality()
    {
        var folder = new Folder("a");

        folder.ShouldBe(folder);
        folder.ShouldNotBe(new Folder("a"));
        new Menu { Label = "a" }.ShouldNotBe(new Menu { Label = "b" });
    }

    // The other side says what the items should be.
    [Fact]
    public void WalkedAgainstAnOrdinaryCollection()
    {
        var tree = new Section("a", new Section("b"), new Section("c"));

        tree.ShouldBe(new[] { new Section("b"), new Section("c") });
        new List<Section> { new("b"), new("c") }.ShouldBe(tree);
        tree.ShouldNotBe(new[] { new Section("b"), new Section("d") });
        tree.ShouldContain(new Section("c"));
    }

    [Fact]
    public void WalkedWhenAskedTo()
    {
        var tree = new Section("a", new Section("b"), new Section("c"));

        tree.ShouldBe(new Section("z", new Section("c"), new Section("b")), ignoreOrder: true);
        tree.ShouldNotBe(new Section("a", new Section("c"), new Section("d")), ignoreOrder: true);
        // As sequences, the comparer compares their items. As two sections, it would compare the two.
        IEnumerable<Section> items = tree;
        items.ShouldBe(new Section("z", new Section("B"), new Section("C")), new TitleIgnoringCase());
        items.ShouldNotBe(new Section("a", new Section("b"), new Section("d")), new TitleIgnoringCase());
    }

    // An item that needn't be enumerable is a value to compare, so walking tells two of these apart.
    [Fact]
    public void AnItemThatIsNotEnumerableIsReachedByWalking()
    {
        new Group(new Dot(1), new Group(new Dot(2))).ShouldBe(new Group(new Dot(1), new Group(new Dot(2))));
        new Group(new Dot(1), new Group(new Dot(2))).ShouldNotBe(new Group(new Dot(1), new Group(new Dot(3))));
        new List<object> { new List<object> { 1 } }.ShouldBe([new List<object> { 1 }]);
        new List<IEnumerable> { new[] { 1 } }.ShouldBe([new[] { 1 }]);
        new Array[] { new[] { 1 } }.ShouldBe([new[] { 1 }]);
        new object[][] { [1] }.ShouldBe([[1]]);
    }

    [Fact]
    public void OwnEqualityShouldFail() =>
        Verify.ShouldFail(() =>
            new Section("a", new Section("x")).ShouldBe(new Section("b", new Section("x")), "Some additional context"));

    [Fact]
    public void ReferenceEqualityShouldFail() =>
        Verify.ShouldFail(() =>
            new Folder("a").ShouldBe(new Folder("a"), "Some additional context"));

    // It is one value, so what is marked is all of it.
    [Fact]
    public void ItemsShouldFail() =>
        Verify.ShouldFail(() =>
            new[] { new Section("a"), new Section("b", new Section("x")) }.ShouldBe([new Section("a"), new Section("c", new Section("x"))], "Some additional context"));

    [Fact]
    public void IgnoringOrderShouldFail() =>
        Verify.ShouldFail(() =>
            new Section("a", new Section("b"), new Section("c")).ShouldBe(new Section("a", new Section("c"), new Section("d")), ignoreOrder: true, "Some additional context"));

    [Fact]
    public void MoreItemsThanAMessageShowsAreCutShort()
    {
        var limit = ShouldlyConfiguration.MaxEnumerableItemsInMessages;
        Section Wide(string title) => new(title, [.. Enumerable.Range(0, limit + 1).Select(i => new Section($"<{i}>"))]);

        var message = Should.Throw<ShouldAssertException>(() => Wide("a").ShouldBe(Wide("b"))).Message;

        message.ShouldContain($"<{limit - 1}>, ...]");
        message.ShouldNotContain($"<{limit}>");
    }

    private sealed class TitleIgnoringCase : IEqualityComparer<Section>
    {
        public bool Equals(Section? x, Section? y) => string.Equals(x?.Title, y?.Title, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode(Section obj) => StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Title);
    }
}
