public class ShouldNotThrowExamples
{
    ITestOutputHelper _testOutputHelper;

    public ShouldNotThrowExamples(ITestOutputHelper testOutputHelper) =>
        _testOutputHelper = testOutputHelper;

    [Fact]
    public void ShouldNotThrowAction()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var denominator = 0;
                Should.NotThrow(() =>
                {
                    var y = homer.Salary / denominator;
                });
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldNotThrowActionExtension()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var denominator = 0;
                var action = () =>
                {
                    var y = homer.Salary / denominator;
                };
                action.ShouldNotThrow();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldNotThrowSpecificException()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var denominator = 0;
                Should.NotThrow<DivideByZeroException>(() =>
                {
                    var y = homer.Salary / denominator;
                });
            },
            _testOutputHelper);
    }

    [Fact]
    public async Task ShouldNotThrowAsyncSpecificException()
    {
        await DocExampleWriter.DocumentAsync(
            async () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var denominator = 0;
                async Task payBonusAsync()
                {
                    await Task.Yield();
                    homer.Salary += homer.Salary / denominator;
                }
                await Should.NotThrowAsync<DivideByZeroException>(() => payBonusAsync());
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldNotThrowFunc()
    {
        DocExampleWriter.Document(
            () =>
            {
                string? name = null;
                Should.NotThrow(() => new Person(name!));
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldNotThrowFuncExtension()
    {
        DocExampleWriter.Document(
            () =>
            {
                string? name = null;
                var func = () => new Person(name!);
                func.ShouldNotThrow();
            },
            _testOutputHelper);
    }

    [Fact]
    public void ShouldNotThrowFuncOfTask()
    {
        DocExampleWriter.Document(
            () =>
            {
                var homer = new Person { Name = "Homer", Salary = 30000 };
                var denominator = 0;
                Should.NotThrow(() =>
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
}