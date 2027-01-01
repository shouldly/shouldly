using Shouldly.Internals.Failures;

namespace Shouldly.Tests.InternalTests;

public class PredicateSourceTests
{
    [Theory]
    [InlineData("x => x > 1", "x > 1")]
    [InlineData("_ => true", "true")]
    [InlineData("@class => @class > 1", "@class > 1")]
    [InlineData("static x => x > 1", "x > 1")]
    [InlineData("(x) => x > 1", "x > 1")]
    [InlineData("(Dictionary<string, int> x) => x.Any(p => p.Value > 1)", "x.Any(p => p.Value > 1)")]
    [InlineData("((int A, int B) x) => x.A > 1", "x.A > 1")]
    [InlineData("x =>\r\n        x > 1 &&\r\n        x < 5", "x > 1 && x < 5")]
    [InlineData("x => x == \"a  b\"", "x == \"a  b\"")]
    public void ReadsTheBodyOfALambda(string source, string body) =>
        PredicateSource.Body(source).ShouldBe(body);

    [Theory]
    [InlineData(null)]
    [InlineData("predicate")]
    [InlineData("Matching(x => x > 1)")]
    [InlineData("big ? x => x > 5 : x => x < 5")]
    public void ReadsNothingElse(string? source) =>
        PredicateSource.Body(source).ShouldBeNull();
}
