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
    public Task FixesATestThatReturnsVoid() => Verify.FixCode<UnawaitedAssertionCodeFix>(
        Test("[Fact]\n    public void Test()", "{|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);"),
        Test("[Fact]\n    public async Task Test()", "await Should.NotThrowAsync(() => Task.CompletedTask);"));

    [Fact]
    public Task FixesATestWithAnAttributeDerivedFromAKnownOne() => Verify.FixCode<UnawaitedAssertionCodeFix>(
        Test("[WindowsOnly]\n    public void Test()", "{|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);"),
        Test("[WindowsOnly]\n    public async Task Test()", "await Should.NotThrowAsync(() => Task.CompletedTask);"));

    [Fact]
    public Task FixesEveryAssertionInATest() => Verify.FixCode<UnawaitedAssertionCodeFix>(
        Test("[Fact]\n    public void Test()",
            "{|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);\n        {|SHLDLY0003:Should.ThrowAsync<Exception>|}(() => Task.CompletedTask);"),
        Test("[Fact]\n    public async Task Test()",
            "await Should.NotThrowAsync(() => Task.CompletedTask);\n        await Should.ThrowAsync<Exception>(() => Task.CompletedTask);"));

    [Fact]
    public Task FixesAnAsyncTest() => Verify.FixCode<UnawaitedAssertionCodeFix>(
        Test("public async Task Test()", "await Task.Yield();\n#pragma warning disable CS4014\n        {|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);"),
        Test("public async Task Test()", "await Task.Yield();\n#pragma warning disable CS4014\n        await Should.NotThrowAsync(() => Task.CompletedTask);"));

    [Theory]
    [InlineData("private void Helper()", "{|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);")]
    [InlineData("[System.Diagnostics.Conditional(\"DEBUG\")]\n    private void Helper()", "{|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);")]
    [InlineData("[Fact]\n    public void Test()", "Action check = () => {|SHLDLY0003:Should.NotThrowAsync|}(() => Task.CompletedTask);")]
    public Task OffersNoFixWhereCallersWouldNotAwait(string signature, string statement) =>
        Verify.FixCode<UnawaitedAssertionCodeFix>(Test(signature, statement), Test(signature, statement));

    [Theory]
    [InlineData("{|SHLDLY0003:work?.ShouldNotThrowAsync|}();")]
    [InlineData("{|SHLDLY0003:work?.ShouldNotThrowAsync|}().ConfigureAwait(false);")]
    public Task OffersNoFixForANullConditionalChain(string statement)
    {
        var code = Test("[Fact]\n    public void Test()", "Func<Task>? work = null;\n        " + statement);
        return Verify.FixCode<UnawaitedAssertionCodeFix>(code, code);
    }

    private static string InVoidMethod(string statement) =>
        Snippet.Around(statement).Replace("public async Task Test(", "public void Test(").Replace("        await Task.Yield();\n", "");

    private static string Test(string signature, string statements) =>
        $$"""
        using System;
        using System.Threading.Tasks;
        using Shouldly;

        public class FactAttribute : Attribute { }
        public class WindowsOnlyAttribute : FactAttribute { }

        public class Tests
        {
            {{signature}}
            {
                {{statements}}
            }
        }
        """;
}
