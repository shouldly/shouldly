namespace Shouldly.Tests.ShouldBeEquivalentTo;

// Two values that enumerate only their own kind have no items to tell them apart by, so they are compared whole, by
// their own equality.
public class SelfEnumeratingScenario
{
    [Fact]
    public void ShouldCompareByTheTypesOwnEquality()
    {
        new Section("a", new Section("b")).ShouldBeEquivalentTo(new Section("a", new Section("b")));
        Should.Throw<ShouldAssertException>(() => new Section("a").ShouldBeEquivalentTo(new Section("b")));
        Should.Throw<ShouldAssertException>(() => new Section("a", new Section("x")).ShouldBeEquivalentTo(new Section("b", new Section("x"))));
        Should.Throw<ShouldAssertException>(() => new Folder("a").ShouldBeEquivalentTo(new Folder("b")));
    }

    [Fact]
    public void ShouldCompareThemInAGraph()
    {
        new { Root = new Section("a") }.ShouldBeEquivalentTo(new { Root = new Section("a") });
        Should.Throw<ShouldAssertException>(() => new { Root = new Section("a") }.ShouldBeEquivalentTo(new { Root = new Section("b") }));

        // The order of a graph's items is no reason to walk a value inside it.
        Should.Throw<ShouldAssertException>(() => new { Root = new Section("a") }.ShouldBeEquivalentTo(new { Root = new Section("b") }, new EquivalencyOptions { IgnoreOrder = true }));
    }

    // Its label is compared as well as its items.
    [Fact]
    public void ShouldWalkOneThatDerivesFromAFrameworkCollection()
    {
        new Menu { new Menu { Label = "a" } }.ShouldBeEquivalentTo(new Menu { new Menu { Label = "a" } });
        Should.Throw<ShouldAssertException>(() => new Menu { new Menu { Label = "a" } }.ShouldBeEquivalentTo(new Menu { new Menu { Label = "b" } }));
    }

    [Fact]
    public void ShouldWalkItAgainstAnOrdinaryCollection()
    {
        new Section("a", new Section("b")).ShouldBeEquivalentTo(new List<Section> { new("b") });
        Should.Throw<ShouldAssertException>(() => new Section("a", new Section("b")).ShouldBeEquivalentTo(new List<Section> { new("c") }));
    }

    [Fact]
    public void ShouldFailWhenAMemberDefinesNoEquality() =>
        Verify.ShouldFail(() =>
            new { Root = new Folder("a") }.ShouldBeEquivalentTo(new { Root = new Folder("a") }, "Some additional context"));
}
