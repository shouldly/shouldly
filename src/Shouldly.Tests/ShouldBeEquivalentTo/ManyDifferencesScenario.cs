namespace Shouldly.Tests.ShouldBeEquivalentTo;

/// <summary>
/// How much a failure shows when much differs: a limited number of differences, and two sequences of plain values whole.
/// </summary>
public class ManyDifferencesScenario
{
    private const string Setting = "(see ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages)";

    [Fact]
    public void ShouldShowTwoSequencesOfPlainValuesWithTheDifferencesMarked()
    {
        var hash = new byte[12];
        hash[5] = 1;
        Verify.ShouldFail(() =>
            hash.ShouldBeEquivalentTo(Enumerable.Repeat((byte)1, 12).ToArray(), "Some additional context"));
    }

    [Fact]
    public void ShouldShowAsManyDifferencesAsTheLimit()
    {
        using var _ = MaxEquivalencyDifferencesScope.Of(2);
        var people = People("Homer", 5);
        Verify.ShouldFail(() =>
            people.ShouldBeEquivalentTo(People("Marge", 5), "Some additional context"));
    }

    [Theory]
    [InlineData(10, null)]
    [InlineData(11, "... and 1 more difference " + Setting)]
    [InlineData(300, "... and 290 more differences " + Setting)]
    public void ShouldSayHowManyDifferencesItLeftOut(int count, string? ending)
    {
        var message = MessageOf(() => People("Homer", count).ShouldBeEquivalentTo(People("Marge", count)));

        message.ShouldContain($"found {count} differences");
        Occurrences(message, "at path:").ShouldBe(10);
        if (ending is null)
            message.ShouldNotContain("more difference");
        else
            message.ShouldEndWith(ending);
    }

    [Fact]
    public void ShouldSayHowManyAreLeftOutWhenOnlyOneIsShown()
    {
        using var _ = MaxEquivalencyDifferencesScope.Of(1);
        var message = MessageOf(() => People("Homer", 2).ShouldBeEquivalentTo(People("Marge", 2)));

        message.ShouldContain("found 2 differences");
        message.ShouldEndWith("... and 1 more difference " + Setting);
    }

    [Fact]
    public void ShouldListTheItemsOfASequenceUpToTheLimit()
    {
        var message = MessageOf(() => new int[10].ShouldBeEquivalentTo(Enumerable.Repeat(1, 10).ToArray()));

        message.ShouldContain("found 10 differences");
        message.ShouldContain("Element [9]");
    }

    [Fact]
    public void ShouldCountASequenceShownWholeAsOneDifference()
    {
        var actual = new Reading("a", new int[20]);
        var expected = new Reading("b", Enumerable.Repeat(1, 20).ToArray());
        var message = MessageOf(() => actual.ShouldBeEquivalentTo(expected));

        message.ShouldContain("found 2 differences");
        message.ShouldContain("Values [System.Int32[]]");
        message.ShouldNotContain("Element [");
    }

    [Fact]
    public void ShouldLimitTheItemsShownOfALongSequence()
    {
        var message = MessageOf(() => new byte[100_000].ShouldBeEquivalentTo(Enumerable.Repeat((byte)1, 100_000).ToArray()));

        message.Length.ShouldBeLessThan(15_000);
        message.ShouldEndWith("*0*, ...]");
    }

    // The two sequences would read the same as far as they are shown.
    [Fact]
    public void ShouldListTheItemsWhenNoneOfThemWouldBeShown()
    {
        using var _ = MaxEnumerableItemsScope.Of(5);
        var expected = Enumerable.Range(0, 40).Select(i => i < 20 ? 0 : i).ToArray();
        var message = MessageOf(() => new int[40].ShouldBeEquivalentTo(expected));

        message.ShouldContain("found 20 differences");
        message.ShouldContain("Element [20]");
        message.ShouldEndWith("... and 10 more differences " + Setting);
    }

    [Fact]
    public void ShouldListStringsAndObjects()
    {
        MessageOf(() => Enumerable.Repeat("a", 20).ToArray().ShouldBeEquivalentTo(Enumerable.Repeat("b", 20).ToArray()))
            .ShouldContain("found 20 differences");
        MessageOf(() => new object?[20].ShouldBeEquivalentTo(Enumerable.Repeat<object?>(new Person("a"), 20).ToArray()))
            .ShouldContain("found 20 differences");
    }

    [Fact]
    public void ShouldMarkNullsAndNaN()
    {
        var actual = Enumerable.Repeat<double?>(null, 11).Concat([double.NaN, 2]).ToArray();
        var expected = Enumerable.Repeat<double?>(1, 11).Concat([double.NaN, 3]).ToArray();

        MessageOf(() => actual.ShouldBeEquivalentTo(expected)).ShouldEndWith("*null*, double.NaN, *2d*]");
    }

    // The two sides of each would read the same, or a rule decided, and only a listed item says so.
    [Fact]
    public void ShouldListValuesThatNeedExplaining()
    {
        var options = new EquivalencyOptions().UseEquality<int>((_, _) => false);
        var message = MessageOf(() => new int[20].ShouldBeEquivalentTo(new int[20], options));

        message.ShouldContain("found 20 differences");
        message.ShouldContain("the equality rule for");
    }

    [Fact]
    public void ShouldLimitTheInnerExceptions()
    {
        var thrown = Should.Throw<ShouldAssertException>(() =>
            Enumerable.Range(0, 30).Select(_ => new Broken()).ToArray()
                .ShouldBeEquivalentTo(Enumerable.Range(0, 30).Select(_ => new { Value = 1 }).ToArray()));

        thrown.Message.ShouldContain("found 30 differences");
        thrown.InnerException.ShouldBeOfType<AggregateException>().InnerExceptions.Count.ShouldBe(10);
    }

    [Fact]
    public void ShouldLeaveOutANoteOnValuesItDoesNotShow()
    {
        var actual = new Family(People("Homer", 10), new Tag("a", 1));
        var expected = new Family(People("Marge", 10), new Tag("a", 2));

        MessageOf(() => actual.ShouldBeEquivalentTo(expected)).ShouldNotContain("own equality");

        using var _ = MaxEquivalencyDifferencesScope.Of(11);
        MessageOf(() => actual.ShouldBeEquivalentTo(expected)).ShouldContain("Tag's own equality");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ShouldRejectALimitBelowOne(int limit) =>
        Should.Throw<ArgumentOutOfRangeException>(() => ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages = limit);

    private static string MessageOf(Action assertion) =>
        Should.Throw<ShouldAssertException>(assertion).Message.Replace("\r\n", "\n");

    private static int Occurrences(string text, string value) =>
        text.Split([value], StringSplitOptions.None).Length - 1;

    private static Person[] People(string name, int count) =>
        Enumerable.Range(0, count).Select(_ => new Person(name)).ToArray();

    private class Person(string name)
    {
        public string Name { get; } = name;
    }

    private record Reading(string Name, int[] Values);

    private record Family(Person[] Members, Tag Tag);

    private class Broken
    {
        public int Value => throw new InvalidOperationException("broken");
    }

    // Equal by its name alone.
    private sealed class Tag(string name, int version) : IEquatable<Tag>
    {
        public string Name { get; } = name;

        public int Version { get; } = version;

        public bool Equals(Tag? other) => other?.Name == Name;

        public override bool Equals(object? obj) => Equals(obj as Tag);

        public override int GetHashCode() => Name.GetHashCode();
    }
}
