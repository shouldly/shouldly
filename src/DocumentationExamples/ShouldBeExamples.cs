public class ShouldBeExamples
{
    ITestOutputHelper _testOutputHelper;

    public ShouldBeExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void Objects()
    {
        DocExampleWriter.Document(
            () =>
            {
                #region ShouldBeObjects

                var theSimpsonsCat = new Cat { Name = "Santas little helper" };
                theSimpsonsCat.Name.ShouldBe("Snowball 2");

                #endregion
            },
            _testOutputHelper);
    }

    [Fact]
    public void Numeric()
    {
        DocExampleWriter.Document(
            () =>
            {
                const decimal pi = 3.14159m;
                pi.ShouldBe(3.24m, 0.01m);
            },
            _testOutputHelper);
    }

    [Fact]
    public void DateTime()
    {
        Thread.CurrentThread.CurrentCulture = new("en-AU");
        DocExampleWriter.Document(
            () =>
            {
                var date = new DateTime(2000, 6, 1);
                date.ShouldBe(new(2000, 6, 1, 1, 0, 1), TimeSpan.FromHours(1));
            },
            _testOutputHelper);
    }

    [Fact]
    public void TimeSpanExample()
    {
        DocExampleWriter.Document(
            () =>
            {
                var timeSpan = TimeSpan.FromHours(1);
                timeSpan.ShouldBe(timeSpan.Add(TimeSpan.FromHours(1.1d)), TimeSpan.FromHours(1));
            },
            _testOutputHelper);
    }

    [Fact]
    public void EnumHeldAsAnInteger()
    {
        DocExampleWriter.Document(
            () =>
            {
                var moesIsClosedOn = 1;
                ((DayOfWeek)moesIsClosedOn).ShouldBe(DayOfWeek.Sunday);
            },
            _testOutputHelper);
    }

    [Fact]
    public void Enumerables()
    {
        DocExampleWriter.Document(
            () =>
            {
                var apu = new Person { Name = "Apu" };
                var homer = new Person { Name = "Homer" };
                var skinner = new Person { Name = "Skinner" };
                var barney = new Person { Name = "Barney" };
                var theBeSharps = new List<Person> { homer, skinner, barney };

                theBeSharps.ShouldBe([apu, homer, skinner, barney]);
            },
            _testOutputHelper);
    }

    [Fact]
    public void EnumerableTypeWithEqualsOverride()
    {
        DocExampleWriter.Document(
            () =>
            {
                var bag = new IdBag(1, 1, 2, 3);
                bag.ShouldBe(new IdBag(2, 1, 2, 3));
            },
            _testOutputHelper);
    }

    [Fact]
    public void ValuesThatReadTheSame()
    {
        DocExampleWriter.Document(
            () =>
            {
                var order = new Order(1, ["Duff Beer"]);
                order.ShouldBe(new Order(1, ["Duff Beer"]));
            },
            _testOutputHelper);
    }

    [Fact]
    public void LongEnumerables()
    {
        DocExampleWriter.Document(
            () =>
            {
                var episodes = Enumerable.Range(1, 12).ToList();
                episodes.ShouldBe([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 13]);
            },
            _testOutputHelper);
    }

    [Fact]
    public void EnumerablesOfNumerics()
    {
        DocExampleWriter.Document(
            () =>
            {
                var firstSet = new[] { 1.23m, 2.34m, 3.45001m };
                var secondSet = new[] { 1.4301m, 2.34m, 3.45m };
                firstSet.ShouldBe(secondSet, 0.1m);
            },
            _testOutputHelper);
    }

    [Fact]
    public void EnumerablesOfStrings()
    {
        DocExampleWriter.Document(
            () =>
            {
                var simpsons = new[] { "Homer", "marge", "Bart" };
                simpsons.ShouldBe(["bart", "HOMER", "Lisa"], Case.Insensitive, ignoreOrder: true);
            },
            _testOutputHelper);
    }

    [Fact]
    public void BooleanExample()
    {
        DocExampleWriter.Document(
            () =>
            {
                const bool myValue = false;
                myValue.ShouldBe(true, "Some additional context");
            },
            _testOutputHelper);
    }
}