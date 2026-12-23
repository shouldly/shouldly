namespace Shouldly.Analyzers.Tests;

using Verify = Verify<UnawaitedAssertionAnalyzer>;

public class UnawaitedAssertionTests
{
    [Theory]
    [InlineData("{|SHLDLY0003:Should.ThrowAsync<Exception>|}(() => service.SaveAsync());")]
    [InlineData("{|SHLDLY0003:Should.NotThrowAsync|}(() => service.SaveAsync());")]
    [InlineData("{|SHLDLY0003:known.Work.ShouldThrowAsync<Exception>|}();")]
    [InlineData("{|SHLDLY0003:known.Work.ShouldNotThrowAsync|}();")]
    [InlineData("{|SHLDLY0003:person?.Work.ShouldNotThrowAsync|}();")]
    [InlineData("{|SHLDLY0003:Should.NotThrowAsync|}(() => service.SaveAsync()).ConfigureAwait(false);")]
    [InlineData("{|SHLDLY0003:known?.Work.ShouldNotThrowAsync|}().ConfigureAwait(false);")]
    [InlineData("Should.Satisfy([() => {|SHLDLY0003:Should.NotThrowAsync|}(() => service.SaveAsync())]);")]
    public Task ReportsATaskNothingReads(string statement) => Verify.Code(InVoidMethod(statement));

    [Fact]
    public Task ReportsItInAnAsyncMethodToo() => Verify.Statements(
        """
        #pragma warning disable CS4014
        {|SHLDLY0003:Should.ThrowAsync<Exception>|}(() => service.SaveAsync());
        """);

    [Theory]
    [InlineData("await Should.ThrowAsync<Exception>(() => service.SaveAsync());")]
    [InlineData("var thrown = await known.Work.ShouldThrowAsync<Exception>();")]
    [InlineData("var assertion = Should.NotThrowAsync(() => service.SaveAsync()); await assertion;")]
    [InlineData("await Task.WhenAll(Should.NotThrowAsync(() => service.SaveAsync()));")]
    [InlineData("_ = Should.NotThrowAsync(() => service.SaveAsync());")]
    [InlineData("Should.NotThrow(() => service.SaveAsync());")]
    [InlineData("#pragma warning disable CS4014\nservice.SaveAsync().ShouldNotBeNull();")]
    public Task IgnoresOneThatIsReadOrNotAsync(string statement) => Verify.Statements(statement);

    [Fact]
    public Task FixesEveryAssertionInAnAsyncMethod() => Verify.FixCode<UnawaitedAssertionCodeFix>(
        Method("async Task", "{|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);\n        {|SHLDLY0003:Should.ThrowAsync<Exception>|}(() => Task.CompletedTask);"),
        Method("async Task", "await Should.NotThrowAsync(() => Task.CompletedTask);\n        await Should.ThrowAsync<Exception>(() => Task.CompletedTask);"));

    [Fact]
    public Task FixesAnAsyncLambda() => Verify.FixCode<UnawaitedAssertionCodeFix>(
        Method("void", "Func<Task> check = async () => { {|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask); };"),
        Method("void", "Func<Task> check = async () => { await Should.NotThrowAsync(() => Task.CompletedTask); };"));

    [Theory]
    [InlineData("void", "{|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);")]
    [InlineData("async Task", "await Task.Yield(); Action check = () => {|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);")]
    [InlineData("async Task", "lock (this) { {|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask); }")]
    [InlineData("async Task", "unsafe { {|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask); }")]
    [InlineData("unsafe async Task", "{|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);")]
    [InlineData("async Task", "Span<int> values = stackalloc int[1]; {|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask); values[0]++;")]
    [InlineData("async Task", "var values = new int[1]; ref var first = ref values[0]; {|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask); first++;")]
    public Task OffersNoFixWhereAwaitIsNotAllowed(string returns, string statement) =>
        Verify.FixCode<UnawaitedAssertionCodeFix>(Method(returns, statement), Method(returns, statement));

    [Fact]
    public Task AwaitsWhatConfigureAwaitReturns() => Verify.FixCode<UnawaitedAssertionCodeFix>(
        Method("async Task", "({|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask)).ConfigureAwait(false);"),
        Method("async Task", "await (Should.NotThrowAsync(() => Task.CompletedTask)).ConfigureAwait(false);"));

    [Fact]
    public Task FixesOneAfterASpanHasGoneOutOfScope() => Verify.FixCode<UnawaitedAssertionCodeFix>(
        Method("async Task", "{ Span<int> values = stackalloc int[1]; values[0]++; }\n        {|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);"),
        Method("async Task", "{ Span<int> values = stackalloc int[1]; values[0]++; }\n        await Should.NotThrowAsync(() => Task.CompletedTask);"));

    [Theory]
    [InlineData("{|SHLDLY0003:work?.ShouldNotThrowAsync|}();")]
    [InlineData("{|SHLDLY0003:work?.ShouldNotThrowAsync|}().ConfigureAwait(false);")]
    [InlineData("({|SHLDLY0003:work?.ShouldNotThrowAsync|}())!.ConfigureAwait(false);")]
    public Task OffersNoFixForANullConditionalChain(string statement)
    {
        var code = Method("async Task", "await Task.Yield(); Func<Task>? work = null;\n        " + statement);
        return Verify.FixCode<UnawaitedAssertionCodeFix>(code, code);
    }

    private static string InVoidMethod(string statement) =>
        Snippet.Around(statement).Replace("public async Task Test(", "public void Test(").Replace("        await Task.Yield();\n", "");

    private static string Method(string returns, string statements) =>
        $$"""
        #pragma warning disable CS1998, CS4014
        using System;
        using System.Threading.Tasks;
        using Shouldly;

        public class Tests
        {
            public {{returns}} Test()
            {
                {{statements}}
            }
        }
        """;
}
