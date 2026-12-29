namespace Shouldly.Tests.ShouldBeEquivalentTo;

/// <summary>
/// Finding which items of two unordered collections pair up only takes a yes or no for each candidate pair, so it
/// stops at a pair's first difference (#1562). That mustn't change which pairs match.
/// </summary>
public class UnorderedMatchingScenario
{
    [Fact]
    public void ShouldStopComparingACandidateAtItsFirstDifference()
    {
        const int count = 100;
        var reads = 0;
        Observed[] Items() => Enumerable.Range(0, count).Select(i => new Observed(i, () => reads++)).ToArray();

        Items().ShouldBeEquivalentTo(Items().Reverse().ToArray(), new EquivalencyOptions { IgnoreOrder = true });

        // Only the pairs that match get as far as the second member, once for each side.
        reads.ShouldBe(2 * count);
    }

    [Fact]
    public void ShouldStopComparingACandidatesItemsAtTheirFirstDifference()
    {
        const int count = 100;
        var reads = 0;
        IEnumerable<Observed[]> Lists() => Enumerable.Range(0, count)
            .Select(i => new[] { new Observed(i, () => { }), new Observed(0, () => reads++) });

        new HashSet<Observed[]>(Lists()).ShouldBeEquivalentTo(new HashSet<Observed[]>(Lists().Reverse()));

        reads.ShouldBe(2 * count);
    }

    // An unordered comparison fails for items with nothing to compare, as an ordered one does.
    [Fact]
    public void ShouldNotMatchItemsWithNoMembersToCompare()
    {
        Should.Throw<ShouldAssertException>(() =>
            new HashSet<Empty> { new() }.ShouldBeEquivalentTo(new HashSet<Empty> { new() }));

        var options = new EquivalencyOptions();
        options.MembersToIgnore.Add(nameof(Named.Name));
        Should.Throw<ShouldAssertException>(() =>
            new HashSet<Named> { new("a") }.ShouldBeEquivalentTo(new HashSet<Named> { new("b") }, options));
    }

    // Each level refers to the next twice, so without remembering the pairs already compared there would be 2^40.
    [Fact]
    public void ShouldCompareWhatAnItemSharesOnce()
    {
        static Shared Chain()
        {
            var node = new Shared();
            for (var i = 0; i < 40; i++)
                node = new() { Left = node, Right = node };
            return node;
        }

        new HashSet<Shared> { Chain() }.ShouldBeEquivalentTo(new HashSet<Shared> { Chain() });
    }

    // Comparing the values of matched entries again would double the work at each level.
    [Fact]
    public void ShouldCompareNestedDictionariesOfAnItemOnce()
    {
        var reads = 0;
        object Nested()
        {
            object value = new Observed(1, () => reads++);
            for (var i = 0; i < 10; i++)
                value = new Dictionary<string, object> { ["next"] = value };
            return value;
        }

        new HashSet<object> { Nested() }.ShouldBeEquivalentTo(new HashSet<object> { Nested() });

        reads.ShouldBe(2);
    }

    [Fact]
    public void ShouldNotMatchItemsWhoseDictionariesDiffer()
    {
        static HashSet<Dictionary<string, int>> Set(params (string Key, int Value)[] entries) =>
            [entries.ToDictionary(entry => entry.Key, entry => entry.Value)];

        Set(("a", 1), ("b", 2)).ShouldBeEquivalentTo(Set(("b", 2), ("a", 1)));

        Should.Throw<ShouldAssertException>(() => Set(("a", 1)).ShouldBeEquivalentTo(Set(("a", 2))));
        Should.Throw<ShouldAssertException>(() => Set(("a", 1)).ShouldBeEquivalentTo(Set(("b", 1))));
        Should.Throw<ShouldAssertException>(() => Set(("a", 1)).ShouldBeEquivalentTo(Set(("a", 1), ("b", 2))));
        Should.Throw<ShouldAssertException>(() => Set(("a", 1), ("b", 2)).ShouldBeEquivalentTo(Set(("a", 1))));
    }

    [Fact]
    public void ShouldNotMatchItemsWithAMemberThatThrows() =>
        Should.Throw<ShouldAssertException>(() =>
            new HashSet<Throwing> { new() }.ShouldBeEquivalentTo(new HashSet<Throwing> { new() }));

    private class Observed(int id, Action onRead)
    {
        public int Id { get; } = id;

        public string Details
        {
            get
            {
                onRead();
                return "same";
            }
        }
    }

    private class Empty;

    private class Named(string name)
    {
        public string Name { get; } = name;
    }

    private class Shared
    {
        public Shared? Left { get; set; }
        public Shared? Right { get; set; }
        public int Value { get; set; }
    }

    private class Throwing
    {
        public int Value => throw new InvalidOperationException("no value");
    }
}
