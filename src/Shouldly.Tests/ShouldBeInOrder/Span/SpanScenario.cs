namespace Shouldly.Tests.ShouldBeInOrder.Span;

public class SpanScenario
{
    [Fact]
    public void ShouldFailWithDefaultDirection()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [5, 4, 3, 2, 1];
            target.ShouldBeInOrder("Some additional context");
        });
    }

    [Fact]
    public void ShouldFailWhenDescendingIsSpecified()
    {
        Verify.ShouldFail(() =>
        {
            ReadOnlySpan<int> target = [1, 2, 3, 4, 5];
            target.ShouldBeInOrder(SortDirection.Descending, "Some additional context");
        });
    }

    [Fact]
    public void ShouldFailWhenDescendingIsSpecifiedAndComparerIsGiven()
    {
        Verify.ShouldFail(() =>
        {
            Span<int> target = [1, 2, 3, 4, 5];
            target.ShouldBeInOrder(SortDirection.Descending, Comparer<int>.Default, "Some additional context");
        });
    }

    [Fact]
    public void ShouldPass()
    {
        ReadOnlySpan<int> ascending = [1, 2, 2, 3];
        ascending.ShouldBeInOrder();
        ascending.ShouldBeInOrder(SortDirection.Ascending);

        Span<int> descending = [3, 2, 2, 1];
        descending.ShouldBeInOrder(SortDirection.Descending);
        descending.ShouldBeInOrder(SortDirection.Descending, (IComparer<int>?)null);

        ReadOnlySpan<int>.Empty.ShouldBeInOrder();
        ReadOnlySpan<string> single = ["only"];
        single.ShouldBeInOrder(SortDirection.Descending, StringComparer.Ordinal);
    }
}
