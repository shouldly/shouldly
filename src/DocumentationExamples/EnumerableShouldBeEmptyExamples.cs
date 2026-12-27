public class EnumerableShouldBeEmptyExamples
{
    ITestOutputHelper _testOutputHelper;

    public EnumerableShouldBeEmptyExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void ShouldBeEmpty()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer" };
                var powerPlantOnTheWeekend = new List<Person> { homer };
                powerPlantOnTheWeekend.ShouldBeEmpty();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldBeEmpty_SelectingWhatToShow()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var mrBurns = new Person { Name = "Mr. Burns", Salary = 1000000 };
                var powerPlant = new List<Person> { homer, mrBurns };

                var overpaid = powerPlant.Where(_ => _.Salary > 50000);
                overpaid.Select(_ => $"{_.Name}: {_.Salary}").ShouldBeEmpty();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldNotBeEmpty()
    {
        DocExampleWriter.Document(
            () =>
            {
                var moesTavernOnTheWeekend = new List<Person>();
                moesTavernOnTheWeekend.ShouldNotBeEmpty();
            }
            , _testOutputHelper);
    }

    [Fact]
    public void ShouldBeNullOrEmpty()
    {
        DocExampleWriter.Document(
            () =>
            {
                var bart = new Person { Name = "Bart" };
                var detentionOnTheLastDayOfSchool = new List<Person> { bart };
                detentionOnTheLastDayOfSchool.ShouldBeNullOrEmpty();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldNotBeNullOrEmpty()
    {
        DocExampleWriter.Document(
            () =>
            {
                List<Person>? springfieldNuclearSafetyInspections = null;
                springfieldNuclearSafetyInspections.ShouldNotBeNullOrEmpty();
            },
            _testOutputHelper);
    }
}