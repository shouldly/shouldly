public class EnumerableShouldBeInOrderExamples
{
    ITestOutputHelper _testOutputHelper;

    public EnumerableShouldBeInOrderExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void ShouldBeInOrder()
    {
        DocExampleWriter.Document(
            () =>
            {
                var simpsonsKidsAges = new List<int> { 1, 10, 8 };
                simpsonsKidsAges.ShouldBeInOrder();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldBeInOrder_Descending()
    {
        DocExampleWriter.Document(
            () =>
            {
                var simpsonsKidsAges = new List<int> { 10, 1, 8 };
                simpsonsKidsAges.ShouldBeInOrder(SortDirection.Descending);
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldBeInOrderWithAComparer()
    {
        #region ShouldBeInOrderWithAComparer

        var barflies = new List<string> { "Carl", "Lenny", "barney" };
        barflies.ShouldBeInOrder(SortDirection.Ascending, StringComparer.Ordinal); // capitals come first

        #endregion
    }

    [Fact]
    public void ShouldNotBeInOrder()
    {
        #region ShouldNotBeInOrder

        int[] numbers = [1, 3, 2];
        numbers.ShouldNotBe([.. numbers.Order()]);           // not in ascending order
        numbers.ShouldNotBe([.. numbers.OrderDescending()]); // not in descending order

        #endregion
    }
}
