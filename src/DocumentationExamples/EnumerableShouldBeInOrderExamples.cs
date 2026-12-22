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
}
