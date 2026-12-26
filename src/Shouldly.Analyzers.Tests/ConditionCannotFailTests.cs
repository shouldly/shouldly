namespace Shouldly.Analyzers.Tests;

using Verify = Verify<ConditionCannotFailAnalyzer>;

public class ConditionCannotFailTests
{
    [Theory]
    [InlineData("""known.ShouldSatisfy([p => {|SHLDLY1006:p.Name.Equals("Homer")|}]);""")]
    [InlineData("""known.ShouldSatisfy([p => { {|SHLDLY1006:p.Name.Equals("Homer")|}; }]);""")]
    [InlineData("""known.ShouldSatisfy(new Action<Person>[] { p => {|SHLDLY1006:p.Name.Equals("Homer")|} });""")]
    [InlineData("""Should.Satisfy([() => known.Age.ShouldBe(3), () => {|SHLDLY1006:names.Contains("a")|}]);""")]
    [InlineData("""known.ShouldSatisfyAllConditions(p => {|SHLDLY1006:p.Name.Equals("Homer")|});""")]
    [InlineData("""known.ShouldSatisfy([{|SHLDLY1006:async|} p => { await Task.Yield(); p.Age.ShouldBe(3); }]);""")]
    [InlineData("""Should.Satisfy([{|SHLDLY1006:async|} () => await service.SaveAsync()]);""")]
    [InlineData("""Should.Satisfy([new Action({|SHLDLY1006:async|} () => await service.SaveAsync())]);""")]
    [InlineData("""Should.NotThrow(new Action({|SHLDLY1006:async|} () => await service.SaveAsync()));""")]
    public Task ReportsAConditionThatCannotFail(string statement) => Verify.Statements("#pragma warning disable CS0618\n" + statement);

    [Theory]
    [InlineData("""known.ShouldSatisfy([p => p.Name.ShouldBe("Homer")]);""")]
    [InlineData("""known.ShouldSatisfy([p => p.Name.Equals("Homer").ShouldBeTrue()]);""")]
    [InlineData("""known.ShouldSatisfy([p => { names.Remove("a"); names.ShouldBeEmpty(); }]);""")]
    [InlineData("""known.ShouldSatisfy([p => names.ForEach(name => name.Equals("a"))]);""")]
    [InlineData("""Should.NotThrow(() => names.Contains("a"));""")]
    [InlineData("""Should.NotThrow(new System.Threading.Timer(async _ => await service.SaveAsync()).Dispose);""")]
    [InlineData("""ShouldBeNullExtensions.ShouldNotBeNull(new Action[] { async () => await service.SaveAsync() });""")]
    [InlineData("""Should.NotThrow(async () => await service.SaveAsync());""")]
    public Task IgnoresOneThatCan(string statement) => Verify.Statements(statement);
}
