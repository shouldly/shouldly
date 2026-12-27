namespace Shouldly.Tests.ShouldBe.EnumerableType;

public class IgnoreOrderFalseIEnumerableMethodYieldBreak
{
    [Fact]
    public void IgnoreOrderFalseIEnumerableMethodYieldBreakShouldFail()
    {
        Verify.ShouldFail(() =>
            GetEmptyEnumerable().ShouldBe([2, 4], false, "Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        GetEmptyEnumerable().ShouldBe([]);
    }

    private static IEnumerable<int> GetEmptyEnumerable()
    {
        yield break;
    }
}