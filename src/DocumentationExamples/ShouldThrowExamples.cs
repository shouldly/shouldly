public class ShouldThrowExamples
{
    ITestOutputHelper _testOutputHelper;

    public ShouldThrowExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void ShouldThrowAction()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var denominator = 1;
                Should.Throw<DivideByZeroException>(() =>
                {
                    var y = homer.Salary / denominator;
                });
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldThrowActionExtension()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var denominator = 1;
                var action = () =>
                {
                    var y = homer.Salary / denominator;
                };
                action.ShouldThrow<DivideByZeroException>();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldThrowFunc()
    {
        DocExampleWriter.Document(
            () => { Should.Throw<ArgumentNullException>(() => new Person("Homer")); },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldThrowFuncExtension()
    {
        DocExampleWriter.Document(
            () =>
            {
                var func = () => new Person("Homer");
                func.ShouldThrow<ArgumentNullException>();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldThrowFuncOfValueType()
    {
        #region ShouldThrowFuncOfValueType

        Func<int> parse = () => int.Parse("D'oh");

        // parse.ShouldThrow<FormatException>() doesn't compile
        Should.Throw<FormatException>(() => parse());

        #endregion
    }

    [Fact]
    public void ShouldThrowFuncOfTask()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var denominator = 1;
                Should.Throw<DivideByZeroException>(() =>
                {
                    var task = Task.Factory.StartNew(
                        () =>
                        {
                            var y = homer.Salary / denominator;
                        });
                    return task;
                });
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldThrowExactly()
    {
        DocExampleWriter.Document(
            () => { Should.ThrowExactly<ArgumentException>(() => new Person(null!)); },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldThrowExactlyExtension()
    {
        DocExampleWriter.Document(
            () =>
            {
                var func = () => new Person(null!);
                func.ShouldThrowExactly<ArgumentException>();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldThrowReturnsTheException()
    {
        DocExampleWriter.Document(
            () =>
            {
                var exception = Should.Throw<ArgumentNullException>(() => new Person(null!));
                exception.ParamName.ShouldBe("firstName");
            },
            _testOutputHelper);
    }
}