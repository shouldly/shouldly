namespace Shouldly.Tests.ShouldAllSatisfy;

public class UnexpectedExceptionScenario
{
    [Fact]
    public void UnexpectedExceptionShouldFail()
    {
        var labels = new[] { "<a>", "", "c>" };
        Verify.ShouldFail(() =>
            labels.ShouldAllSatisfy(label =>
            {
                if (label.Length == 0)
                    throw new InvalidOperationException("The label is empty.");

                label.ShouldStartWith("<");
            }));
    }

    [Fact]
    public void KeepsTheFirstUnexpectedExceptionAsTheInnerException()
    {
        var thrown = new List<Exception>();

        var ex = Should.Throw<ShouldAssertException>(() =>
            new[] { 1, 2, 3 }.ShouldAllSatisfy(x =>
            {
                x.ShouldBeGreaterThan(1);
                if (x > 1)
                {
                    thrown.Add(new InvalidOperationException($"Could not check {x}."));
                    throw thrown.Last();
                }
            }));

        thrown.Count.ShouldBe(2);
        ex.InnerException.ShouldBeSameAs(thrown[0]);
    }

    [Fact]
    public void AssertionFailuresHaveNoInnerException()
    {
        var ex = Should.Throw<ShouldAssertException>(() =>
            new[] { 1, 2 }.ShouldAllSatisfy(x => x.ShouldBe(0)));

        ex.InnerException.ShouldBeNull();
    }
}