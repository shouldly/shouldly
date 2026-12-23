public class ShouldBePositiveNegativeExamples
{
    ITestOutputHelper _testOutputHelper;

    public ShouldBePositiveNegativeExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void ShouldBePositive()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = -500 };
                homer.Salary.ShouldBePositive();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldBeNegative()
    {
        DocExampleWriter.Document(
            () =>
            {
                var mrBurns = new Person { Name = "Mr. Burns", Salary = 30000 };
                mrBurns.Salary.ShouldBeNegative();
            },
            _testOutputHelper);
    }

    [Fact]
    public void NotNegativeNotPositive()
    {
        #region NotNegativeNotPositive

        var balance = 0;
        balance.ShouldBeGreaterThanOrEqualTo(0); // not negative
        balance.ShouldBeLessThanOrEqualTo(0);    // not positive

        #endregion
    }
}
