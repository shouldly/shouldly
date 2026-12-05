namespace Shouldly.Tests.ShouldBeUnique.Span;

public class SpanScenario
{
    [Fact]
    public void SpanScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2, 2, 3, 3, 3];
            target.ShouldBeUnique("Some additional context");
        });
    }

    [Fact]
    public void ComparerScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<string> target = ["a", "B", "A"];
            target.ShouldBeUnique(StringComparer.OrdinalIgnoreCase, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> target = [1, 2, 3];
        target.ShouldBeUnique();

        Span<string> mutable = ["a", "B", "A"];
        mutable.ShouldBeUnique();
        Should.Throw<ShouldAssertException>(() =>
        {
            Span<string> mixedCase = ["a", "B", "A"];
            mixedCase.ShouldBeUnique(StringComparer.OrdinalIgnoreCase);
        });
    }
}
