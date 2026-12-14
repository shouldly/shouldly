using Shouldly.Tests.TestHelpers;

namespace Shouldly.Tests.ShouldAllSatisfy;

public class ManyFailuresScenario
{
    [Fact]
    public void MoreFailuresThanAMessageShowsShouldFail()
    {
        using var _ = MaxEnumerableItemsScope.Of(2);
        var numbers = new[] { 0, 1, 0, 2, 3, 4 };
        var seen = new List<int>();

        Verify.ShouldFail(() =>
            numbers.ShouldAllSatisfy(x =>
            {
                seen.Add(x);
                x.ShouldBe(0);
            }));

        // Stops at the first failure the message has no room for, so a long or endless sequence is read no further.
        seen.ShouldBe([0, 1, 0, 2, 3]);
    }

    [Fact]
    public void AsManyFailuresAsAMessageShowsAreAllReported()
    {
        using var _ = MaxEnumerableItemsScope.Of(2);

        var ex = Should.Throw<ShouldAssertException>(() =>
            new[] { 1, 0, 2 }.ShouldAllSatisfy(x => x.ShouldBe(0)));

        ex.Message.ShouldContain("Element [0]");
        ex.Message.ShouldContain("Element [2]");
        ex.Message.ShouldNotContain("...\r\n\r\n---");
    }

    [Fact]
    public void KeepsAnUnexpectedExceptionFromTheFailureTheMessageHasNoRoomFor()
    {
        using var _ = MaxEnumerableItemsScope.Of(1);
        var unexpected = new InvalidOperationException("Could not check 2.");

        var ex = Should.Throw<ShouldAssertException>(() =>
            new[] { 1, 2, 3 }.ShouldAllSatisfy(x =>
            {
                if (x == 2)
                    throw unexpected;

                x.ShouldBe(0);
            }));

        ex.InnerException.ShouldBeSameAs(unexpected);
        ex.Message.ShouldNotContain("InvalidOperationException");
    }
}