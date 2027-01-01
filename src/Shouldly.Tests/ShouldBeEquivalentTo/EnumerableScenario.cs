namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class EnumerableScenario
{
    [Fact]
    public void ShouldFailWhenListIsTooShort()
    {
        var subject = new[] { 1, 2, 3, 4 };
        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(new[] { 1, 2, 3, 4, 5 }, "Some additional context"));
    }

    [Fact]
    public void ShouldFailWhenListIsTooLong()
    {
        var subject = new[] { 1, 2, 3, 4, 5, 6 };
        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(new[] { 1, 2, 3, 4, 5 }, "Some additional context"));
    }

    [Fact]
    public void ShouldFailWhenListsDoNotMatch()
    {
        var subject = new[] { 1, 2, 6, 4, 5 };
        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(new[] { 1, 2, 3, 4, 5 }, "Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        var subject = new[] { 1, 2, 6, 4, 5 };
        subject.ShouldBeEquivalentTo(new[] { 1, 2, 6, 4, 5 });
    }

    [Fact]
    public void ShouldSayWhereAMultidimensionalArrayDiffers()
    {
        var subject = new int[2, 3, 4];
        subject[1, 0, 2] = 1;

        Should.Throw<ShouldAssertException>(() => subject.ShouldBeEquivalentTo(new int[2, 3, 4]))
            .Message.ShouldContain("Element [1,0,2] [System.Int32]");
    }

    // The text of a path takes several times the memory of comparing two items (#1563).
    [Fact]
    public void ShouldNotWritePathsOutForItemsThatAreEqual()
    {
        const int count = 10_000;
        var subject = Enumerable.Range(0, count).ToArray();
        var expected = Enumerable.Range(0, count).ToArray();
        subject.ShouldBeEquivalentTo(expected);

        var before = GC.GetAllocatedBytesForCurrentThread();
        subject.ShouldBeEquivalentTo(expected);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        (allocated / count).ShouldBeLessThan(250);
    }
}
