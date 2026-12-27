namespace Shouldly.Tests.ShouldBe.Span;

public class StringCaseScenario
{
    [Fact]
    public void StringCaseScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<string> target = ["foo", "BAR"];
            target.ShouldBe(["foo", "bar"], Case.Sensitive, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<string> target = ["foo", "BAR"];
        target.ShouldBe(["FOO", "bar"], Case.Insensitive);
        target.ShouldBe(["foo", "BAR"], Case.Sensitive);

        Span<string> mutable = ["foo", "BAR"];
        mutable.ShouldBe(["FOO", "bar"], Case.Insensitive);
    }

    [Fact]
    public void DifferentLengthsFail() =>
        Should.Throw<ShouldAssertException>(() =>
        {
            ReadOnlySpan<string> target = ["foo"];
            target.ShouldBe(["foo", "bar"], Case.Insensitive);
        });
}
