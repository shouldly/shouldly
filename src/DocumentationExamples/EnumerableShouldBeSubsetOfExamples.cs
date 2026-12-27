public class EnumerableShouldBeSubsetOfExamples
{
    ITestOutputHelper _testOutputHelper;

    public EnumerableShouldBeSubsetOfExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void ShouldBeSubsetOf()
    {
        DocExampleWriter.Document(
            () =>
            {
                var lisa = new Person { Name = "Lisa" };
                var bart = new Person { Name = "Bart" };
                var maggie = new Person { Name = "Maggie" };
                var homer = new Person { Name = "Homer" };
                var marge = new Person { Name = "Marge" };
                var ralph = new Person { Name = "Ralph" };
                var simpsonsKids = new List<Person> { bart, lisa, maggie, ralph };
                var simpsonsFamily = new List<Person> { lisa, bart, maggie, homer, marge };

                simpsonsKids.ShouldBeSubsetOf(simpsonsFamily);
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldBeSupersetOf()
    {
        #region ShouldBeSupersetOf

        int[] numbers = [1, 2, 3];
        int[] required = [2, 3];

        required.ShouldBeSubsetOf(numbers); // numbers contains 2 and 3

        #endregion
    }
}