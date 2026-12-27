namespace Shouldly.Analyzers.Tests;

using Verify = Verify<AssertionOnTaskAnalyzer>;

public class AssertionOnTaskTests
{
    [Theory]
    [InlineData("{|SHLDLY1003:service.FindAsync().ShouldNotBeNull|}();")]
    [InlineData("var found = await {|SHLDLY1003:service.FindAsync().ShouldNotBeNull|}();")]
    [InlineData("{|SHLDLY1003:service.FindAsync().ShouldNotBe|}(null);")]
    [InlineData("{|SHLDLY1003:service.FindAsync().ShouldNotBeOfType<Person>|}();")]
    [InlineData("{|SHLDLY1003:service.FindAsync().ShouldNotBeAssignableTo<Person>|}();")]
    [InlineData("{|SHLDLY1003:service.FindAsync().ShouldNotBeSameAs|}(known);")]
    [InlineData("{|SHLDLY1003:service.CountAsync().ShouldNotBeOfType<int>|}();")]
    [InlineData("{|SHLDLY1003:service.SaveAsync().ShouldNotBeOfType<ValueTask>|}();")]
    [InlineData("{|SHLDLY1003:service.SaveFastAsync().ShouldNotBeOfType<Task>|}();")]
    [InlineData("{|SHLDLY1003:service.SaveFastAsync().ShouldNotBeOfType<ValueTask<int>>|}();")]
    [InlineData("{|SHLDLY1003:service.FindAsync().ShouldNotBeOfType<Task>|}();")]
    [InlineData("{|SHLDLY1003:service.TryStart().ShouldNotBeOfType<Person>|}();")]
    [InlineData("var found = service.FindAsync(); {|SHLDLY1003:found.ShouldNotBeNull|}();")]
    public Task ReportsAnAssertionATaskAlwaysPasses(string statement) => Verify.Statements(WithoutCS4014(statement));

    [Theory]
    [InlineData("(await service.FindAsync()).ShouldNotBeNull();")]
    [InlineData("service.Running.ShouldNotBeNull();")]
    [InlineData("service.TryStart().ShouldNotBeNull();")]
    [InlineData("service.TryStart().ShouldNotBe(null);")]
    [InlineData("var started = service.TryStart(); started.ShouldNotBeNull();")]
    [InlineData("var saving = service.SaveAsync(); saving.ShouldNotBeNull(); await saving;")]
    [InlineData("service.FindAsync().ShouldNotBeSameAs(service.FindAsync());")]
    [InlineData("service.SaveAsync().ShouldBeOfType<Task>();")]
    [InlineData("service.SaveAsync().ShouldNotBeOfType<Task>();")]
    [InlineData("service.SaveAsync().ShouldNotBeOfType(typeof(Task));")]
    [InlineData("service.SaveFastAsync().ShouldNotBeOfType<ValueTask>();")]
    [InlineData("service.SaveAsync().ShouldNotBeOfType<Task<int>>();")]
    [InlineData("known.ShouldNotBeNull();")]
    public Task IgnoresAnAssertionThatIsAboutTheTask(string statement) => Verify.Statements(WithoutCS4014(statement));

    private static string WithoutCS4014(string statement) => "#pragma warning disable CS4014\n" + statement;
}
