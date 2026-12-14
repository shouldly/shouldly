using System.Collections.Immutable;

namespace Shouldly.Tests.ShouldAllSatisfy;

public class StringArrayScenario
{
    [Fact]
    public void StringArrayScenarioShouldFail()
    {
        var labels = new[] { "<a>", "b>", "<c>", "<d" };
        Verify.ShouldFail(() =>
            labels.ShouldAllSatisfy(
                label =>
                {
                    label.ShouldStartWith("<");
                    label.ShouldEndWith(">");
                },
                "Some additional context"));
    }

    [Fact]
    public void NullActualShouldFail()
    {
        string[]? labels = null;
        Verify.ShouldFail(() =>
            labels!.ShouldAllSatisfy(label => label.ShouldNotBeEmpty(), "Some additional context"));
    }

    [Fact]
    public void DefaultImmutableArrayShouldFail()
    {
        ImmutableArray<string> labels = default;

        var ex = Should.Throw<ShouldAssertException>(() =>
            labels.ShouldAllSatisfy(label => label.ShouldNotBeEmpty()));

        ex.Message.ShouldContain("but was");
        ex.Message.ShouldContain("null");
    }

    [Fact]
    public void NullConditionShouldThrowArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => new[] { "<a>" }.ShouldAllSatisfy((Action<string>)null!))
            .ParamName.ShouldBe("elementCondition");
        Should.Throw<ArgumentNullException>(() => Array.Empty<string>().ShouldAllSatisfy((Action<string>)null!))
            .ParamName.ShouldBe("elementCondition");
    }

    [Fact]
    public void ShouldPass()
    {
        new[] { "<a>", "<b>" }.ShouldAllSatisfy(label =>
        {
            label.ShouldStartWith("<");
            label.ShouldEndWith(">");
        });
    }

    [Fact]
    public void ShouldPassWhenEmpty()
    {
        Array.Empty<string>().ShouldAllSatisfy(label => label.ShouldBe("never run"));
    }

    [Fact]
    public void RunsTheConditionOnceForEveryElement()
    {
        var seen = new List<int>();

        Should.Throw<ShouldAssertException>(() =>
            new[] { 1, 2, 3 }.ShouldAllSatisfy(x =>
            {
                seen.Add(x);
                x.ShouldBe(2);
            }));

        seen.ShouldBe([1, 2, 3]);
    }
}
