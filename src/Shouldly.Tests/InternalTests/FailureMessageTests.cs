namespace Shouldly.Tests.InternalTests;

public class FailureMessageTests
{
    [Fact]
    public void ActualValuesUseTheSameLineEndingsAsTheRestOfTheMessage()
    {
        var number = 5;
        var instance = new object();

        CheckLineEndings(() => number.ShouldBe(6));
        CheckLineEndings(() => instance.ShouldBeSameAs(new object()));
        CheckLineEndings(() => new[] { "a" }.ShouldBe(["b"]));
        CheckLineEndings(() => new[] { 1, 2 }.ShouldNotBe([2, 1], ignoreOrder: true));
        CheckLineEndings(() => new IdBag(1, 2).ShouldNotBe<IdBag>(new IdBag(1, 3)));
    }

    [Fact]
    public void SameAsUsesTheMessageLineBreakEvenWhenTheInstancesAreEqualByValue()
    {
        var instance = new string('x', 1);
        var message = Should.Throw<ShouldAssertException>(() => instance.ShouldBeSameAs(new string('x', 1))).Message;

        message.ShouldEndWith("\"x\"" + StringHelpers.LineBreak + "    which is a different instance (the two are equal by value)");
    }

    [Fact]
    public void DifferenceLinesUseTheSameLineEndingsAsTheRestOfTheMessage()
    {
        CheckLineEndings(() => "cat".ShouldBe("dog"));
        CheckLineEndings(() => new HashSet<int> { 1, 2 }.ShouldBe(new HashSet<int> { 3, 4 }));
        CheckLineEndings(() => new[] { 1.0, 2.0 }.ShouldBe([3.5, 4.0], 0.1, ignoreOrder: true));
    }

    [Fact]
    public void SeparateLineDiffsUseTheMessageLineBreak()
    {
        var formatter = new DifferenceHighlighting.LineDiffFormatter(Case.Sensitive);
        var diff = formatter.FormatLineDiff("one\nsame\ntwo", "ONE\nsame\nTWO");

        diff.ShouldContain("Expected: one" + StringHelpers.LineBreak + "Actual:   ONE");
        diff.ShouldContain("Expected: two" + StringHelpers.LineBreak + "Actual:   TWO");
    }

    [Fact]
    public void MultipleFailuresUseTheSameLineEndingsAsTheRestOfTheMessage()
    {
        var number = 5;
        var task = new TaskCompletionSource<int>();
        task.SetException([new Exception("first"), new Exception("second")]);

        CheckLineEndings(() => number.ShouldSatisfy([n => n.ShouldBe(1), n => n.ShouldBe(2)]));
        CheckLineEndings(() => new { A = 1, B = 2 }.ShouldBeEquivalentTo(new { A = 2, B = 3 }));
        CheckLineEndings(() => task.Task.ShouldBeCompletedSuccessfully());
    }

    [Fact]
    public void CustomMessagesKeepTheirOwnLineEndings()
    {
        const string details = "first\r\nsecond\nthird";
        var number = 5;
        var message = Should.Throw<ShouldAssertException>(() => number.ShouldBe(6, details)).Message;

        message.ShouldEndWith(details);
    }

    [Fact]
    public void IndentingContextKeepsItsLineEndings()
    {
        var message = ShouldAssertException.For(1, null, "one", "ShouldBeTwo")
            .Context("Log", "first\r\nsecond\nthird")
            .Message;

        message.ShouldEndWith("Log:" + StringHelpers.LineBreak + "    first\r\n    second\n    third");
    }

    [Fact]
    public void IndentingAnExceptionKeepsItsLineEndingsAndBlankLines()
    {
        var message = Should.Throw<ShouldAssertException>(() =>
            Should.Satisfy([() => throw new Exception("first\r\n\r\nsecond\nthird")])).Message;

        message.ShouldContain("    first\r\n\r\n    second\n    third");
    }

    private static void CheckLineEndings(Action assertion)
    {
        var message = Should.Throw<ShouldAssertException>(assertion).Message;
        var lf = message.Replace("\r\n", "\n");
        message.ShouldBeOneOf([lf, lf.Replace("\n", "\r\n")]);
    }
}
