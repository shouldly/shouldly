namespace Shouldly.Tests;

/// <summary>
/// A failure message ends every line in <see cref="Environment.NewLine"/>, whatever the text in it uses (#1547).
/// <see cref="Verify"/> checks the same of every message it is given.
/// </summary>
public class LineEndingTests
{
    [Fact]
    public void ShouldBe() =>
        MessageOf(() => 5.ShouldBe(6)).ShouldBe("5\n    should be\n6\n    but was not");

    [Fact]
    public void ShouldBeOfAVariable()
    {
        var five = 5;
        MessageOf(() => five.ShouldBe(6)).ShouldBe("five\n    should be\n6\n    but was\n5");
    }

    [Fact]
    public void ShouldBeSameAs()
    {
        object one = "one", two = "two";
        MessageOf(() => one.ShouldBeSameAs(two))
            .ShouldBe("one\n    should be same as\n\"two\"\n    but was\n\"one\"\n    which is a different instance");
    }

    [Fact]
    public void ShouldBeSameAsWhenEqualByValue()
    {
        object one = new string('x', 1), other = new string('x', 1);
        MessageOf(() => one.ShouldBeSameAs(other))
            .ShouldEndWith("\"x\"\n    which is a different instance (the two are equal by value)");
    }

    [Fact]
    public void Collections()
    {
        int[] numbers = [1, 2];
        string[] words = ["a", "b"];
        var set = new HashSet<int> { 1, 2 };
        double[] doubles = [1, 2];

        ShouldEndEveryLineAlike(() => numbers.ShouldBe([3, 4]));
        ShouldEndEveryLineAlike(() => numbers.ShouldBe([3, 4], ignoreOrder: true));
        ShouldEndEveryLineAlike(() => numbers.ShouldNotBe([2, 1], ignoreOrder: true));
        ShouldEndEveryLineAlike(() => words.ShouldBe(["c", "d"]));
        ShouldEndEveryLineAlike(() => set.ShouldBe(new HashSet<int> { 3, 4 }));
        ShouldEndEveryLineAlike(() => doubles.ShouldBe([3, 4], 0.1));
        ShouldEndEveryLineAlike(() => doubles.ShouldBe([3, 4], 0.1, ignoreOrder: true));
        ShouldEndEveryLineAlike(() => new IdBag(1, 2).ShouldNotBe<IdBag>(new IdBag(1, 3)));
        ShouldEndEveryLineAlike(() => numbers.ShouldBeEquivalentTo(new[] { 3, 4 }));
    }

    [Fact]
    public void StringDifferences()
    {
        const string text = "one\r\ntwo\r\nthree";
        var longText = new string('a', 300);

        ShouldEndEveryLineAlike(() => "cat".ShouldBe("dog"));
        ShouldEndEveryLineAlike(() => "one\nsame\ntwo".ShouldBe("ONE\nsame\nTWO"));
        ShouldEndEveryLineAlike(() => text.ShouldBe("one\ntwo\nthree"));
        ShouldEndEveryLineAlike(() => text.ShouldBe("one\r\n2\r\nthree"));
        ShouldEndEveryLineAlike(() => longText.ShouldBe("b" + longText[2..] + "b"));
    }

    [Fact]
    public void SeveralErrors()
    {
        var task = new TaskCompletionSource<int>();
        task.SetException([new FormatException("first"), new FormatException("second")]);

        ShouldEndEveryLineAlike(() => 5.ShouldSatisfy([x => x.ShouldBe(6), x => x.ShouldBe(7, "two\r\nlines")]));
        ShouldEndEveryLineAlike(() => new { A = 1, B = 2 }.ShouldBeEquivalentTo(new { A = 2, B = 3 }));
        ShouldEndEveryLineAlike(() => task.Task.ShouldBeCompletedSuccessfully());
        MessageOf(() => Should.Satisfy([() => throw new FormatException("first\r\n\r\nsecond\nthird")]))
            .ShouldContain("    first\n\n    second\n    third");
    }

    [Fact]
    public void TextFromTheCaller()
    {
        var value = new TwoLines();

        MessageOf(() => value.ShouldBeNull("custom\r\nmessage"))
            .ShouldBe("value\n    should be null but was\nfirst\nsecond\n\nAdditional Info:\n    custom\nmessage");
        ShouldEndEveryLineAlike(() => Should.Throw<InvalidOperationException>(() => throw new FormatException("two\r\nlines")));
        ShouldEndEveryLineAlike(() => value.ShouldBeGreaterThan(new TwoLines()));
    }

    [Fact]
    public void ACustomAssertion()
    {
        LineFeedsOf(ShouldAssertException.For(5, "custom\r\nmessage", "five", "ShouldBeSix")
                .ExpectedInWords("six,\r\nor so")
                .Context("The\r\nlabel", "one\r\ntwo")
                .Message)
            .ShouldBe("five\n    should be six\nsix,\nor so\n    but was\n5\n\nAdditional Info:\n    custom\nmessage\n\nThe\nlabel:\n    one\n    two");

        Verify.ShouldEndEveryLineAlike(
            new ExpectedActualShouldlyMessage(6, 5, "custom\r\nmessage", "ShouldBe", "five").ToString());
    }

    [Fact]
    public void ShouldMatchApproved() =>
        Verify.ShouldEndEveryLineAlike(
            new ShouldMatchApprovedException("two\r\nlines", "received", "approved", viewerNotPresent: true).Message);

    private static void ShouldEndEveryLineAlike(Action failingAssertion) =>
        MessageOf(failingAssertion);

    private static string MessageOf(Action failingAssertion) =>
        LineFeedsOf(Should.Throw<ShouldAssertException>(failingAssertion).Message);

    // Checks the line endings, then replaces them so that a test can spell the message out.
    private static string LineFeedsOf(string message)
    {
        Verify.ShouldEndEveryLineAlike(message);
        return message.Replace(Environment.NewLine, "\n");
    }

    private sealed class TwoLines : IComparable<TwoLines>
    {
        public int CompareTo(TwoLines? other) => throw new ArgumentException("two\r\nlines");

        public override string ToString() => "first\r\nsecond";
    }
}
