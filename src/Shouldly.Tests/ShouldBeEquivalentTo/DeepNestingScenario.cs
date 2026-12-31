namespace Shouldly.Tests.ShouldBeEquivalentTo;

/// <summary>
/// Values that nest without end, because a member returns a new one each time, and graphs too deep for the stack. A
/// stack overflow ends the process, so without the guards these tests end the run rather than fail.
/// </summary>
public class DeepNestingScenario
{
    private const int StackSize = 1536 * 1024;

    [Fact]
    public void StructWithAComputedMemberOfItsOwnTypeIsCompared()
    {
        new Vector(3, 4).ShouldBeEquivalentTo(new Vector(3, 4));
        new[] { new Vector(0, 0) }.ShouldBeEquivalentTo(new[] { new Vector(0, 0) });

        var message = Should.Throw<ShouldAssertException>(() => new Vector(3, 4).ShouldBeEquivalentTo(new Vector(3, 5))).Message;
        message.ShouldContain("Y [System.Double]");
        message.ShouldNotContain("Stopped comparing");
    }

    // Each Next is a value not met before, so only that the two are the same ends this.
    [Fact]
    public void EqualStructsWhoseComputedMembersNeverRepeatAreEquivalent() =>
        new Counter(1).ShouldBeEquivalentTo(new Counter(1));

    [Fact]
    public void DifferentStructsWhoseComputedMembersNeverRepeatFail()
    {
        var message = FailureOf(() => new Counter(1).ShouldBeEquivalentTo(new Counter(2)));

        message.ShouldContain("found 11 differences");
        message.ShouldContain("N [System.Int32]");
        ShouldSayItStopped(message, nameof(Counter));
    }

    // Two ways on from each of a handful of values: without the values met being remembered, every route is walked.
    [Fact]
    public void ComputedMembersThatLeadToTheSameValuesAreComparedOnce()
    {
        new Permutation(1, 2, 3, 4, 5).ShouldBeEquivalentTo(new Permutation(1, 2, 3, 4, 5));

        FailureOf(() => new Permutation(1, 2, 3, 4, 5).ShouldBeEquivalentTo(new Permutation(1, 2, 3, 4, 6)))
            .ShouldNotContain("Stopped comparing");
    }

    // As a Roslyn SyntaxToken does: its trivia hold the token they belong to.
    [Fact]
    public void StructsThatLeadBackToEachOtherThroughACollectionAreCompared()
    {
        new Token("a").ShouldBeEquivalentTo(new Token("a"));
        new Token(new('a', 2)).ShouldBeEquivalentTo(new Token(new('a', 2)));

        FailureOf(() => new Token("a").ShouldBeEquivalentTo(new Token("b"))).ShouldNotContain("Stopped comparing");
    }

    // The inner values equal the outer ones by their own Equals, which must not pass for having compared them.
    [Fact]
    public void StructInsideOneItEqualsByALooseEqualityIsStillCompared() =>
        Should.Throw<ShouldAssertException>(() =>
                new Loose(1, "a", new Loose(1, "b", null)).ShouldBeEquivalentTo(new Loose(1, "a", new Loose(1, "c", null))))
            .Message.ShouldContain("Inner");

    // As above, for what the struct holds. Mono's RuntimeHelpers.Equals would ask it.
    [Fact]
    public void StructHoldingAnObjectWithALooseEqualityIsStillCompared() =>
        Should.Throw<ShouldAssertException>(() =>
                new Cursor(new(0, new(1, null))).ShouldBeEquivalentTo(new Cursor(new(0, new(2, null)))))
            .Message.ShouldContain("Next");

    [Fact]
    public void EveryOneOfTheSameStructsInACollectionIsReported()
    {
        var actual = new Tree(0, [new(1, []), new(1, [])]);
        var expected = new Tree(0, [new(2, []), new(2, [])]);

        Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(expected)).Message.ShouldContain("found 2 differences");
    }

    [Fact]
    public void ClassWhoseMemberReturnsANewInstanceFails() =>
        ShouldSayItStopped(FailureOf(() => new Endless(1).ShouldBeEquivalentTo(new Endless(1))), nameof(Endless));

    // The record struct's own ToString never ends, so the failure can't show the value in place of its expression.
    [Fact]
    public void FailureWithoutAnExpressionDoesNotWriteTheValueOut()
    {
        var message = FailureOf(() =>
        {
            using (ShouldlyConfiguration.AllowStackWalking())
                new EndlessRecord(1).ShouldBeEquivalentTo(new EndlessRecord(2), customMessage: null, actualExpression: null);
        });

        ShouldSayItStopped(message, nameof(EndlessRecord));
    }

    [Fact]
    public void DictionaryKeyThatCannotBeWrittenOutIsCompared() =>
        new Dictionary<EndlessRecord, int> { [new(1)] = 1 }.ShouldBeEquivalentTo(new Dictionary<EndlessRecord, int> { [new(1)] = 1 });

    // Nor can it show such a value in a difference found before the comparison was stopped.
    [Fact]
    public void DifferencesFoundBeforeStoppingDoNotWriteTheirValuesOut()
    {
        ShouldNameTheRecord(FailureOf(() => new Faulty(throws: true).ShouldBeEquivalentTo(new Faulty(throws: false))));
        ShouldNameTheRecord(FailureOf(() => new Faulty(throws: false).ShouldBeEquivalentTo(new Faulty(throws: true))));
        ShouldNameTheRecord(FailureOf(() =>
            new Holder { Record = null }.ShouldBeEquivalentTo(new Holder { Record = new(1) })));
        ShouldNameTheRecord(FailureOf(() =>
            new Holder { Keys = { [new EndlessRecord(1)] = 1 } }.ShouldBeEquivalentTo(
                new Holder(),
                new EquivalencyOptions().UseOwnEquality<EndlessRecord>())));

        ShouldNameTheRecord(FailureOf(() =>
            new Holder { Keys = { [new EndlessRecord(1)] = 1 } }.ShouldBeEquivalentTo(
                new Holder { Keys = { [new EndlessRecord(1)] = 2 } })));

        // A leaf is still shown.
        FailureOf(() => new Holder { Name = "one" }.ShouldBeEquivalentTo(new Holder { Name = "two" })).ShouldContain("\"two\"");

        static void ShouldNameTheRecord(string message)
        {
            message.ShouldContain("found 2 differences");
            ShouldSayItStopped(message, nameof(EndlessRecord));
        }
    }

    // Where the comparison stopped is shown in the place of the difference that the note is on.
    [Fact]
    public void NoteOnValuesLeftOutOfAStoppedComparisonIsLeftOutToo()
    {
        MessageOf(items: 9).ShouldContain("Loose's own equality");
        MessageOf(items: 10).ShouldNotContain("Loose's own equality");

        static string MessageOf(int items)
        {
            var message = FailureOf(() =>
                new Mixed(new int[items], new(1, "a", null)).ShouldBeEquivalentTo(
                    new Mixed(Enumerable.Repeat(1, items).ToArray(), new(1, "b", null))));
            ShouldSayItStopped(message, nameof(Endless));
            return message;
        }
    }

    // An element of a set or a dictionary is tried against the others by a comparison of its own.
    [Fact]
    public void ReachingTheEndOfTheStackInsideAnUnorderedCollectionFails()
    {
        ShouldSayItStopped(
            FailureOf(() => new HashSet<Endless> { new(1) }.ShouldBeEquivalentTo(new HashSet<Endless> { new(1) })),
            nameof(Endless));

        var message = FailureOf(() => new Dictionary<string, Endless> { ["a"] = new(1) }.ShouldBeEquivalentTo(new Dictionary<string, Endless> { ["a"] = new(1) }));
        ShouldSayItStopped(message, nameof(Endless));
        message.ShouldContain("[\"a\"]");
    }

    [Fact]
    public void WayRoundAnEndlessMemberIsAsTheFailureSays()
    {
        new Endless(1).ShouldBeEquivalentTo(new Endless(1), new EquivalencyOptions { MembersToIgnore = { nameof(Endless.Next) } });

        new Counter(1).ShouldBeEquivalentTo(new Counter(1), new EquivalencyOptions().UseOwnEquality<Counter>());
    }

    [Fact]
    public void LongLinkedListIsCompared()
    {
        OnAStackOf(4 * StackSize, () => LinkedNode.List(2000).ShouldBeEquivalentTo(LinkedNode.List(2000))).ShouldBeNull();

        var message = OnAStackOf(4 * StackSize, () => LinkedNode.List(2000).ShouldBeEquivalentTo(LinkedNode.List(2000, last: -1)))
            .ShouldBeOfType<ShouldAssertException>().Message;
        message.ShouldContain("... 1981 more levels ...");
        message.ShouldContain("Value [System.Int32]");
        message.Length.ShouldBeLessThan(5000);
    }

    [Fact]
    public void LinkedListTooLongForTheStackFails() =>
        ShouldSayItStopped(FailureOf(() => LinkedNode.List(100_000).ShouldBeEquivalentTo(LinkedNode.List(100_000))), nameof(LinkedNode));

    private static void ShouldSayItStopped(string message, string type)
    {
        message.ShouldContain("Stopped comparing at");
        message.ShouldContain(type);
        message.ShouldContain("more levels ...");
        message.ShouldContain(nameof(EquivalencyOptions.MembersToIgnore));
        message.Length.ShouldBeLessThan(20_000);
    }

    private static string FailureOf(Action assertion) =>
        OnAStackOf(StackSize, assertion).ShouldBeOfType<ShouldAssertException>().Message;

    private static Exception? OnAStackOf(int size, Action assertion)
    {
        Exception? thrown = null;
        var thread = new Thread(
            () =>
            {
                try
                {
                    assertion();
                }
                catch (Exception exception)
                {
                    thrown = exception;
                }
            },
            size);
        thread.Start();
        thread.Join();
        return thrown;
    }

    public readonly record struct Vector(double X, double Y)
    {
        public double Length => Math.Sqrt(X * X + Y * Y);
        public Vector Normalized => new(X / Length, Y / Length);
    }

    public readonly struct Counter(int n)
    {
        public int N => n;
        public Counter Next => new(n + 1);
    }

    public readonly struct Permutation(int a, int b, int c, int d, int e)
    {
        public int First => a;
        public Permutation Swapped => new(b, a, c, d, e);
        public Permutation Rotated => new(b, c, d, e, a);
        public Permutation Reversed => new(e, d, c, b, a);
    }

    public readonly struct Token(string text)
    {
        public string Text => text;
        public Trivia[] Trivia => [new(this)];
    }

    public readonly struct Trivia(Token token)
    {
        public Token Token => token;
    }

    public readonly struct Loose(int id, string name, object? inner) : IEquatable<Loose>
    {
        public int Id => id;
        public string Name => name;
        public object? Inner => inner;

        public bool Equals(Loose other) => Id == other.Id;

        public override bool Equals(object? obj) => obj is Loose other && Equals(other);

        public override int GetHashCode() => Id;
    }

    public readonly struct Cursor(LooseState state)
    {
        public int Value => state.Value;
        public Cursor? Next => state.Next is { } next ? new Cursor(next) : null;
    }

    public sealed class LooseState(int value, LooseState? next)
    {
        public int Value => value;
        public LooseState? Next => next;

        public override bool Equals(object? obj) => obj is LooseState;

        public override int GetHashCode() => 0;
    }

    public readonly struct Tree(int value, List<Tree> children)
    {
        public int Value => value;
        public List<Tree> Children => children;
    }

    public class Endless(int n)
    {
        public int N => n;
        public Endless Next => new(n + 1);
    }

    public readonly record struct EndlessRecord(int N)
    {
        public EndlessRecord Next => new(N + 1);
    }

    public class Faulty(bool throws)
    {
        public EndlessRecord Record => throws ? throw new InvalidOperationException("no record") : new(1);
        public Endless Next => new(1);
    }

    public class Mixed(int[] items, Loose loose)
    {
        public int[] Items => items;
        public Loose Loose => loose;
        public Endless Next => new(1);
    }

    public class Holder
    {
        public string? Name { get; set; }
        public EndlessRecord? Record { get; set; }
        public Dictionary<object, int> Keys { get; } = [];
        public Endless Next => new(1);
    }

    public class LinkedNode
    {
        public int Value { get; set; }
        public LinkedNode? Next { get; set; }

        public static LinkedNode List(int length, int? last = null)
        {
            var head = new LinkedNode { Value = last ?? length };
            for (var value = length - 1; value > 0; value--)
                head = new() { Value = value, Next = head };

            return head;
        }
    }
}
