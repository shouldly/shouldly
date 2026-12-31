namespace Shouldly.Tests.ShouldBeEquivalentTo;

// The equality rules given to EquivalencyOptions.UseEquality decide for one comparison what the registered rules
// (see EqualityRuleScenario) decide for all: two values a rule covers are compared by the rule, whole, wherever they
// sit in the graph.
public class OptionsEqualityRuleScenario
{
    private static readonly DateTime Noon = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static EquivalencyOptions WithinASecond() =>
        new EquivalencyOptions().UseEquality<DateTime>((expected, actual) =>
            (expected - actual).Duration() <= TimeSpan.FromSeconds(1));

    private static EquivalencyOptions IgnoringCase() =>
        new EquivalencyOptions().UseEquality(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void ShouldPassWhenTheRuleSaysTheValuesAreEqual()
    {
        var subject = new Order { Id = 1, Placed = Noon.AddMilliseconds(500) };

        subject.ShouldBeEquivalentTo(new Order { Id = 1, Placed = Noon }, WithinASecond());
    }

    [Fact]
    public void ShouldFailWhenTheRuleSaysTheValuesDiffer()
    {
        var subject = new Order { Id = 1, Placed = Noon.AddSeconds(2) };

        var exception = Should.Throw<ShouldAssertException>(() =>
            subject.ShouldBeEquivalentTo(new Order { Id = 1, Placed = Noon }, WithinASecond()));

        exception.Message.ShouldContain("Placed [System.DateTime]");
        exception.Message.ShouldContain("the equality rule for DateTime says they are not equal");
    }

    [Fact]
    public void ShouldFailWhenAMemberTheRuleCoversDiffers()
    {
        var subject = new Customer { Name = "ada", City = "london" };

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(new Customer { Name = "ADA", City = "Paris" }, IgnoringCase(), "Some additional context"));
    }

    [Fact]
    public void ShouldCompareValuesAtAnyDepthByTheRule()
    {
        new Customer { Name = "ada", Tags = ["vip", "new"] }
            .ShouldBeEquivalentTo(new Customer { Name = "ADA", Tags = ["VIP", "NEW"] }, IgnoringCase());

        new Dictionary<string, string> { ["key"] = "value" }
            .ShouldBeEquivalentTo(new Dictionary<string, string> { ["KEY"] = "VALUE" }, IgnoringCase());

        new { Placed = (DateTime?)Noon.AddMilliseconds(500) }
            .ShouldBeEquivalentTo(new { Placed = (DateTime?)Noon }, WithinASecond());

        Should.Throw<ShouldAssertException>(() =>
            new Dictionary<string, string> { ["key"] = "value" }
                .ShouldBeEquivalentTo(new Dictionary<string, string> { ["KEY"] = "other" }, IgnoringCase()));
    }

    [Fact]
    public void ShouldMatchElementsByTheRuleWhenOrderIsIgnored()
    {
        var options = new EquivalencyOptions { IgnoreOrder = true }.UseEquality(StringComparer.OrdinalIgnoreCase);

        new[] { "a", "b" }.ShouldBeEquivalentTo(new[] { "B", "A" }, options);
        Should.Throw<ShouldAssertException>(() => new[] { "a", "b" }.ShouldBeEquivalentTo(new[] { "B", "C" }, options));
    }

    [Fact]
    public void ShouldApplyTheRuleToSubtypes()
    {
        var anyNodes = new EquivalencyOptions().UseEquality<Node>((_, _) => true);

        new Leaf("a").ShouldBeEquivalentTo(new Leaf("b"), anyNodes);
        new Branch(new Leaf("a")).ShouldBeEquivalentTo(new Branch(new Leaf("b"), new Leaf("c")), anyNodes);
    }

    [Fact]
    public void ShouldUseTheMostSpecificRule()
    {
        static bool SameText(Leaf expected, Leaf actual) => expected.Text == actual.Text;

        foreach (var options in new[]
                 {
                     new EquivalencyOptions().UseEquality<Node>((_, _) => true).UseEquality<Leaf>(SameText),
                     new EquivalencyOptions().UseEquality<Leaf>(SameText).UseEquality<Node>((_, _) => true)
                 })
        {
            new Branch(new Leaf("a")).ShouldBeEquivalentTo(new Branch(new Leaf("b")), options);
            new Leaf("a").ShouldBeEquivalentTo(new Leaf("a"), options);
            Should.Throw<ShouldAssertException>(() => new Leaf("a").ShouldBeEquivalentTo(new Leaf("b"), options));
        }
    }

    [Fact]
    public void ShouldUseTheRuleAddedLastOfEquallySpecificOnes()
    {
        var options = new EquivalencyOptions()
            .UseEquality<string>((_, _) => false)
            .UseEquality<string>((_, _) => true);

        "a".ShouldBeEquivalentTo("b", options);
    }

    // Node's registered rule says two leaves with different text differ, and CaseInsensitiveLeaf's that two whose
    // text differs only in case are equal (see ModuleInitializer). The comparison's own rules are asked first.
    [Fact]
    public void ShouldPreferTheRulesOfTheOptionsToRegisteredOnes()
    {
        Should.Throw<ShouldAssertException>(() => new Leaf("A").ShouldBeEquivalentTo(new Leaf("a")));
        new Leaf("A").ShouldBeEquivalentTo(
            new Leaf("a"),
            new EquivalencyOptions().UseEquality<Leaf>((expected, actual) =>
                string.Equals(expected.Text, actual.Text, StringComparison.OrdinalIgnoreCase)));

        // Even over a registered rule for a more specific type.
        Should.Throw<ShouldAssertException>(() =>
            new CaseInsensitiveLeaf("A").ShouldBeEquivalentTo(
                new CaseInsensitiveLeaf("a"),
                new EquivalencyOptions().UseEquality<Node>(Node.DeepEquals)));
    }

    [Fact]
    public void ShouldUseRegisteredRulesForValuesTheOptionsDoNotCover()
    {
        var subject = new { Placed = Noon.AddMilliseconds(500), Payload = (Node)new Leaf("a") };

        subject.ShouldBeEquivalentTo(new { Placed = Noon, Payload = (Node)new Leaf("a") }, WithinASecond());
        var exception = Should.Throw<ShouldAssertException>(() =>
            subject.ShouldBeEquivalentTo(new { Placed = Noon, Payload = (Node)new Leaf("b") }, WithinASecond()));

        exception.Message.ShouldContain("the equality rule for Node says they are not equal");
        exception.Message.ShouldNotContain("Placed");
    }

    // A rule decides a value whole, so the options for what is walked don't reach inside it.
    [Fact]
    public void ShouldCompareAValueTheRuleCoversWhole()
    {
        var byId = new EquivalencyOptions().UseEquality<Customer>((expected, actual) => expected.Id == actual.Id);

        new Customer { Id = 1, Name = "Ada" }.ShouldBeEquivalentTo(new Customer { Id = 1, Name = "Grace" }, byId);
        new[] { new Customer { Id = 1, Tags = ["a"] } }
            .ShouldBeEquivalentTo(new[] { new Customer { Id = 1, Tags = ["b", "c"] } }, byId);

        byId.MembersToIgnore.Add(nameof(Customer.Id));
        Should.Throw<ShouldAssertException>(() =>
            new Customer { Id = 1 }.ShouldBeEquivalentTo(new Customer { Id = 2 }, byId));
    }

    [Fact]
    public void ShouldNeverCallTheRuleWithNull()
    {
        var options = new EquivalencyOptions().UseEquality<string>((expected, actual) => expected.Length == actual.Length);

        new Customer { Name = null }.ShouldBeEquivalentTo(new Customer { Name = null }, options);
        new Customer { Name = "Ada" }.ShouldBeEquivalentTo(new Customer { Name = "Bob" }, options);
        Should.Throw<ShouldAssertException>(() =>
            new Customer { Name = "Ada" }.ShouldBeEquivalentTo(new Customer { Name = null }, options));
        Should.Throw<ShouldAssertException>(() =>
            new Customer { Name = null }.ShouldBeEquivalentTo(new Customer { Name = "Ada" }, options));
    }

    [Fact]
    public void ShouldOnlyApplyTheRuleToComparisonsGivenTheOptions()
    {
        var options = IgnoringCase();
        "a".ShouldBeEquivalentTo("A", options);

        Should.Throw<ShouldAssertException>(() => "a".ShouldBeEquivalentTo("A"));
        Should.Throw<ShouldAssertException>(() => "a".ShouldBeEquivalentTo("A", new EquivalencyOptions()));
        Should.Throw<ShouldAssertException>(() => "a".ShouldBe("A"));
    }

    [Fact]
    public void ShouldReturnTheOptionsToChainCalls()
    {
        var options = new EquivalencyOptions();

        options.UseEquality<string>((_, _) => true).ShouldBeSameAs(options);
        options.UseEquality(StringComparer.Ordinal).ShouldBeSameAs(options);
    }

    [Fact]
    public void ShouldRejectANullRule()
    {
        var options = new EquivalencyOptions();

        Should.Throw<ArgumentNullException>(() => options.UseEquality<string>((Func<string, string, bool>)null!))
            .ParamName.ShouldBe("equal");
        Should.Throw<ArgumentNullException>(() => options.UseEquality<string>((IEqualityComparer<string>)null!))
            .ParamName.ShouldBe("comparer");
    }

    private class Order
    {
        public int Id { get; set; }
        public DateTime Placed { get; set; }
    }

    private class Customer
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? City { get; set; }
        public List<string> Tags { get; set; } = [];
    }
}
