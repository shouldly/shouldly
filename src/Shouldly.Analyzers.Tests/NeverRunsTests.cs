namespace Shouldly.Analyzers.Tests;

using Verify = Verify<NeverRunsAnalyzer>;

public class NeverRunsTests
{
    [Theory]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.SaveFastAsync());")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.CountAsync());")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => { return service.SaveFastAsync(); });")]
    [InlineData("{|SHLDLY1004:Should.NotThrow<ArgumentException>|}(() => service.SaveFastAsync());")]
    [InlineData("Func<ValueTask> save = () => service.SaveFastAsync(); {|SHLDLY1004:save.ShouldNotThrow|}();")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.StreamAsync());")]
    [InlineData("{|SHLDLY1004:Should.NotThrow|}(() => service.Handler);")]
    [InlineData("{|SHLDLY1004:Should.CompleteIn|}(() => service.SaveFastAsync(), TimeSpan.FromSeconds(1));")]
    [InlineData("await {|SHLDLY1004:Should.CompleteIn|}(() => service.SaveFastAsync(), TimeSpan.FromSeconds(1));")]
    public Task ReportsWorkThatIsReturnedButNotRun(string statement) => Verify.Statements(statement);

    [Theory]
    [InlineData("Should.NotThrow(() => service.SaveAsync());")]
    [InlineData("Should.NotThrow(async () => await service.SaveFastAsync());")]
    [InlineData("await Should.NotThrow(() => service.SaveFastAsync());")]
    [InlineData("Should.NotThrow(() => service.SaveFastAsync().AsTask());")]
    [InlineData("Should.NotThrow(service.Handler);")]
    [InlineData("Should.NotThrow(() => service.BuildHandler());")]
    [InlineData("Should.NotThrow(() => { Func<ValueTask> save = () => { return service.SaveFastAsync(); }; });")]
    [InlineData("Should.Throw<Exception>(() => service.SaveFastAsync());")]
    [InlineData("Should.CompleteIn(() => service.SaveAsync(), TimeSpan.FromSeconds(1));")]
    [InlineData("Should.NotThrow(() => known.Name);")]
    public Task IgnoresWorkThatIsRun(string statement) => Verify.Statements(statement);
}
