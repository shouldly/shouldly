namespace Shouldly.Tests.ShouldContain.Span;

public class ComparerScenario
{
    [Fact]
    public void ComparerScenarioShouldFail()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<string> target = ["Elephant", "Lion"];
            target.ShouldContain("TIGER", StringComparer.OrdinalIgnoreCase, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<string> target = ["Elephant", "Lion"];
        target.ShouldContain("LION", StringComparer.OrdinalIgnoreCase);

        Span<string> mutable = ["Elephant", "Lion"];
        mutable.ShouldContain("LION", StringComparer.OrdinalIgnoreCase);
    }
}
