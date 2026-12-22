public class EnumerableShouldHaveSingleItemExamples
{
    ITestOutputHelper _testOutputHelper;

    public EnumerableShouldHaveSingleItemExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void ShouldHaveSingleItem()
    {
        DocExampleWriter.Document(
            () =>
            {
                var maggie = new Person { Name = "Maggie" };
                var homer = new Person { Name = "Homer" };
                var simpsonsBabies = new List<Person> { homer, maggie };
                simpsonsBabies.ShouldHaveSingleItem();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldHaveSingleItem_Matching()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var lenny = new Person { Name = "Lenny", Salary = 40000 };
                var sectorSevenG = new List<Person> { homer, lenny };

                var worker = sectorSevenG.Where(p => p.Name == "Homer").ShouldHaveSingleItem();
                worker.Salary.ShouldBe(40000);
            },
            _testOutputHelper);
    }
}