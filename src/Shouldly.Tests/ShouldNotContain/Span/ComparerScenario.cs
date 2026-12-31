namespace Shouldly.Tests.ShouldNotContain.Span;

public class ComparerScenario
{
    [Fact]
    public void ComparerScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<string> target = ["Elephant", "Lion"];
            target.ShouldNotContain("LION", StringComparer.OrdinalIgnoreCase, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<string> target = ["Elephant", "Lion"];
        target.ShouldNotContain("TIGER", StringComparer.OrdinalIgnoreCase);

        Span<string> mutable = ["Elephant", "Lion"];
        mutable.ShouldNotContain("TIGER", StringComparer.OrdinalIgnoreCase);
    }
}
