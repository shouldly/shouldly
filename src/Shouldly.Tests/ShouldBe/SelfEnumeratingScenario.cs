using System.Collections;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// A type that enumerates its own kind, such as a tree node enumerating its children, is compared by its own value as
/// well as by its items, so two nodes are not equal by their children alone (issue #1579).
/// </summary>
public class SelfEnumeratingScenario
{
    [Fact]
    public void DifferentNodesShouldFail()
    {
        Should.Throw<ShouldAssertException>(() => new TreeNode("a").ShouldBe(new TreeNode("b")));
    }

    [Fact]
    public void EqualNodesShouldPass()
    {
        new TreeNode("a").ShouldBe(new TreeNode("a"));
        new TreeNode("root", new TreeNode("child")).ShouldBe(new TreeNode("root", new TreeNode("child")));
    }

    [Fact]
    public void ShouldContainADifferentNodeShouldFail()
    {
        Should.Throw<ShouldAssertException>(() => new[] { new TreeNode("a") }.ShouldContain(new TreeNode("b")));
    }

    [Fact]
    public void NestedChildrenThatDifferDeepInTheTreeShouldFail()
    {
        var actual = new TreeNode("root", new TreeNode("child", new TreeNode("leaf")));
        var expected = new TreeNode("root", new TreeNode("child", new TreeNode("other")));

        Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected));
    }

    [Fact]
    public void AnArrayOfNodesWithADifferentNodeShouldFail()
    {
        Should.Throw<ShouldAssertException>(() => new[] { new TreeNode("a") }.ShouldBe(new[] { new TreeNode("b") }));
    }

    [Fact]
    public void OrdinaryCollectionsAreStillComparedByTheirItems()
    {
        new List<int> { 1, 2 }.ShouldBe(new List<int> { 1, 2 });
        new[] { 1, 2 }.ShouldBe(new[] { 1, 2 });
        new Dictionary<string, int> { ["a"] = 1 }.ShouldBe(new Dictionary<string, int> { ["a"] = 1 });
        "abc".ShouldBe("abc");
        new List<object> { 1 }.ShouldBe(new List<object> { 1 });

        Should.Throw<ShouldAssertException>(() => new List<int> { 1, 2 }.ShouldBe(new List<int> { 2, 1 }));
    }

    [Fact]
    public void SelfReferentialValuesDoNotRecurseWithoutEnd()
    {
        new SelfEnumerableNode("a").ShouldBe(new SelfEnumerableNode("a"));
        Should.Throw<ShouldAssertException>(() => new SelfEnumerableNode("a").ShouldBe(new SelfEnumerableNode("b")));
    }

    [Fact]
    public void SelfEnumerableItemsAreReadThroughTheInterfaceThatEnumeratesItsOwnKind()
    {
        var actual = new ExplicitViewNode("root", new ExplicitViewNode("a"));
        var expected = new ExplicitViewNode("root", new ExplicitViewNode("b"));

        Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected));
        IEnumerable<ExplicitViewNode> actualSequence = actual;
        IEnumerable<ExplicitViewNode> expectedSequence = expected;
        Should.Throw<ShouldAssertException>(() => actualSequence.ShouldBe(expectedSequence, ignoreOrder: true));
        new ExplicitViewNode("root", new ExplicitViewNode("a")).ShouldBe(new ExplicitViewNode("root", new ExplicitViewNode("a")));

        var multipleActual = new MultipleViewNode("root", new MultipleViewNode("a"));
        var multipleExpected = new MultipleViewNode("root", new MultipleViewNode("b"));
        IEnumerable<MultipleViewNode> multipleSequence = multipleActual;
        Should.Throw<ShouldAssertException>(() => multipleSequence.ShouldBe(multipleExpected));
    }

    [Fact]
    public void OrderedComparisonOfSelfEnumerablePreservesTheCapture()
    {
        var actual = new SinglePassNode("root", new SinglePassNode("a"));
        var expected = new SinglePassNode("root", new SinglePassNode("b"));

        IEnumerable<SinglePassNode> actualSequence = actual;
        IEnumerable<SinglePassNode> expectedSequence = expected;
        var message = Should.Throw<ShouldAssertException>(() =>
            actualSequence.ShouldBe(expectedSequence)).Message;

        actual.EnumerationCount.ShouldBe(1);
        expected.EnumerationCount.ShouldBe(1);
        message.ShouldContain("first difference at index 0: they differ (expected [] (b), actual [] (a))");
    }

    [Fact]
    public void PlainOrderedSequenceWithSameItemsInAnotherOrderSaysSo()
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            new[] { 2, 3, 1 }.ShouldBe(new[] { 1, 2, 3 })).Message;

        message.ShouldContain("the items are the same, in another order");
    }

    [Fact]
    public void SelfEnumerableWhoseOwnEqualityPassesButItemsDifferShowsTheItemDifference()
    {
        var actual = new UncomparedChildrenNode("root", new UncomparedChildrenNode("a"));
        var expected = new UncomparedChildrenNode("root", new UncomparedChildrenNode("b"));

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBe(expected)).Message;

        message.ShouldContain("first difference at index 0: they differ (expected [] (b), actual [] (a))");
        message.ShouldNotContain("the items are the same, in another order");
    }

    [Fact]
    public void SelfEnumerableWhoseOwnEqualityFailsKeepsOwnEqualityWording()
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            new TreeNode("a").ShouldBe(new TreeNode("b"))).Message;

        message.ShouldContain("""at Name, they differ (expected "b", actual "a")""");
        message.ShouldNotContain("first difference at index");
    }

    [Fact]
    public void NestedCollectionsAreStillComparedByTheirItems()
    {
        new[] { new[] { 1, 2 }, new[] { 3 } }.ShouldBe(new[] { new[] { 1, 2 }, new[] { 3 } });
        new object[] { new[] { 1 }, new[] { 2 } }.ShouldBe(new object[] { new[] { 1 }, new[] { 2 } });
        new object[][] { new object[] { 1 }, new object[] { 2 } }.ShouldBe(new object[][] { new object[] { 1 }, new object[] { 2 } });
        new List<List<int>> { new() { 1 }, new() { 2 } }.ShouldBe(new List<List<int>> { new() { 1 }, new() { 2 } });
        new List<object[]> { new object[] { 1 } }.ShouldBe(new List<object[]> { new object[] { 1 } });
        new[] { new List<int> { 1 } }.ShouldBe(new[] { new List<int> { 1 } });
        Should.Throw<ShouldAssertException>(() => new[] { new[] { 1 } }.ShouldBe(new[] { new[] { 2 } }));
    }

    private sealed record TreeNode(string Name, TreeNode? Child = null) : IEnumerable<TreeNode>
    {
        public IEnumerator<TreeNode> GetEnumerator()
        {
            if (Child is not null)
                yield return Child;
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    // The non-generic IEnumerable is a different view from the IEnumerable<T> that enumerates its own kind.
    private sealed class ExplicitViewNode(string name, params ExplicitViewNode[] children) : IEnumerable<ExplicitViewNode>
    {
        public string Name { get; } = name;

        public IEnumerator<ExplicitViewNode> GetEnumerator() => ((IEnumerable<ExplicitViewNode>)children).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => new List<ExplicitViewNode>().GetEnumerator();

        public override bool Equals(object? obj) => obj is ExplicitViewNode other && other.Name == Name;

        public override int GetHashCode() => Name.GetHashCode();

        public override string ToString() => Name;
    }

    // Implements a second IEnumerable<T> beside the one that enumerates its own kind.
    private sealed class MultipleViewNode(string name, params MultipleViewNode[] children) : IEnumerable<MultipleViewNode>, IEnumerable<int>
    {
        public string Name { get; } = name;

        public IEnumerator<MultipleViewNode> GetEnumerator() => ((IEnumerable<MultipleViewNode>)children).GetEnumerator();

        IEnumerator<int> IEnumerable<int>.GetEnumerator() => ((IEnumerable<int>)[1, 2, 3]).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override bool Equals(object? obj) => obj is MultipleViewNode other && other.Name == Name;

        public override int GetHashCode() => Name.GetHashCode();

        public override string ToString() => Name;
    }

    // A sequence that can only be read once, so comparing it twice reads it empty the second time.
    private sealed class SinglePassNode : IEnumerable<SinglePassNode>
    {
        private readonly IEnumerator<SinglePassNode> _children;

        public SinglePassNode(string name, params SinglePassNode[] children)
        {
            Name = name;
            _children = ((IEnumerable<SinglePassNode>)children).GetEnumerator();
        }

        public string Name { get; }

        public int EnumerationCount { get; private set; }

        public IEnumerator<SinglePassNode> GetEnumerator()
        {
            EnumerationCount++;
            if (EnumerationCount > 1)
                yield break;

            while (_children.MoveNext())
                yield return _children.Current;
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override bool Equals(object? obj) => obj is SinglePassNode other && other.Name == Name;

        public override int GetHashCode() => Name.GetHashCode();

        public override string ToString() => Name;
    }

    // Its own equality compares only its name, so two values can be equal by it while their items differ.
    private sealed class UncomparedChildrenNode(string name, params UncomparedChildrenNode[] children) : IEnumerable<UncomparedChildrenNode>
    {
        public string Name { get; } = name;

        public IEnumerator<UncomparedChildrenNode> GetEnumerator() =>
            ((IEnumerable<UncomparedChildrenNode>)children).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override bool Equals(object? obj) => obj is UncomparedChildrenNode other && other.Name == Name;

        public override int GetHashCode() => Name.GetHashCode();

        public override string ToString() => Name;
    }

    private sealed class SelfEnumerableNode(string name) : IEnumerable<SelfEnumerableNode>
    {
        public string Name { get; } = name;

        public IEnumerator<SelfEnumerableNode> GetEnumerator()
        {
            yield return this;
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override bool Equals(object? obj) => obj is SelfEnumerableNode other && other.Name == Name;

        public override int GetHashCode() => Name.GetHashCode();
    }
}
