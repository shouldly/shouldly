public class EnumerableShouldAllBeEqualExamples
{
    ITestOutputHelper _testOutputHelper;

    public EnumerableShouldAllBeEqualExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void ShouldAllBeEqual()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var lenny = new Person { Name = "Lenny", Salary = 30000 };
                var carl = new Person { Name = "Carl", Salary = 35000 };
                var plantWorkers = new List<Person> { homer, lenny, carl };

                plantWorkers.Select(p => p.Salary).ShouldAllBeEqual();
            },
            _testOutputHelper);
    }
}
