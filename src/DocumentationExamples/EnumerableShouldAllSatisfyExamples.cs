public class EnumerableShouldAllSatisfyExamples
{
    ITestOutputHelper _testOutputHelper;

    public EnumerableShouldAllSatisfyExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void ShouldAllSatisfy()
    {
        DocExampleWriter.Document(
            () =>
            {
                var mrBurns = new Person { Name = "Mr.Burns", Salary = 3000000 };
                var kentBrockman = new Person { Name = "Kent Brockman", Salary = 3000000 };
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var millionaires = new List<Person> { mrBurns, kentBrockman, homer };

                millionaires.ShouldAllSatisfy(m =>
                {
                    m.Name.ShouldNotBeNullOrWhiteSpace();
                    m.Salary.ShouldBeGreaterThan(1000000);
                });
            },
            _testOutputHelper);
    }
}
