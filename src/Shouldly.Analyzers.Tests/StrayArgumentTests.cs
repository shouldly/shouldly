namespace Shouldly.Analyzers.Tests;

using Verify = Verify<StrayArgumentAnalyzer>;

public class StrayArgumentTests
{
    [Theory]
    [InlineData("""names.ShouldContain("a", "b", {|SHLDLY1005:"c"|});""")]
    [InlineData("""names.ShouldNotContain("a", known.Name, {|SHLDLY1005:known.Name|});""")]
    [InlineData("""known.Name.ShouldBe("Homer", "expected {0}", {|SHLDLY1005:"Homer"|});""")]
    [InlineData("""Should.NotThrow(() => { }, "message", {|SHLDLY1005:"other"|});""")]
    [InlineData("""names.ShouldContain(n => n == "a", "message", {|SHLDLY1005:"b"|}, {|SHLDLY1005:"c"|});""")]
    public Task ReportsAnArgumentTheCheckIgnores(string statement) => Verify.Statements(statement);

    [Theory]
    [InlineData("""names.ShouldContain("a", "message");""")]
    [InlineData("""names.ShouldContain("a", "message", actualExpression: "names");""")]
    [InlineData("""names.ShouldContain("a", "message", null);""")]
    public Task IgnoresOneThatIsMeant(string statement) => Verify.Statements(statement);

    [Theory]
    [InlineData("""actual.ShouldBe("Homer", customMessage, actualExpression);""")]
    [InlineData("""var expression = actualExpression ?? "name"; actual.ShouldBe("Homer", customMessage, expression);""")]
    [InlineData("""Should.NotThrow(() => actual.ShouldBe("Homer", customMessage, actualExpression));""")]
    [InlineData("""actual.ShouldBe("Homer", customMessage, {|SHLDLY1005:"Marge"|});""")]
    public Task IgnoresACustomAssertionPassingItsExpressionOn(string statements) => Verify.Code(
        $$"""
        using System.Runtime.CompilerServices;
        using Shouldly;

        public static class CustomAssertions
        {
            public static void ShouldBeHomer(this string actual, string? customMessage = null,
                [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
            {
                {{statements}}
            }
        }
        """);
}
