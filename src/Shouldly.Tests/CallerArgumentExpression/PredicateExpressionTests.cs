using System.Linq.Expressions;
using System.Runtime.CompilerServices;

namespace Shouldly.Tests.CallerArgumentExpression;

public class PredicateExpressionTests
{
    [Fact]
    public void ShowsTheConditionAsItWasWritten()
    {
        int[] numbers = [1];
        Colour[] colours = [Colour.Red];

        ConditionIn(() => numbers.ShouldContain(x => x != Known.One)).ShouldBe("x != Known.One");
        ConditionIn(() => numbers.ShouldContain(x => x == int.MaxValue)).ShouldBe("x == int.MaxValue");
        ConditionIn(() => numbers.ShouldContain(x => x == Known.One, 3)).ShouldBe("x == Known.One");
        ConditionIn(() => numbers.ShouldNotContain(x => x == Known.One)).ShouldBe("x == Known.One");
        ConditionIn(() => colours.ShouldAllBe(c => c == Colour.Blue)).ShouldBe("c == Colour.Blue");
    }

    [Fact]
    public void ShowsTheConditionOnASpanAsItWasWritten()
    {
        ConditionIn(() => new[] { 1 }.AsSpan().ShouldContain(x => x != Known.One)).ShouldBe("x != Known.One");
        ConditionIn(() => new[] { 1 }.AsSpan().ShouldContain(x => x == Known.One, 3)).ShouldBe("x == Known.One");
        ConditionIn(() => new[] { 1 }.AsSpan().ShouldNotContain(x => x == Known.One)).ShouldBe("x == Known.One");
        ConditionIn(() => new[] { 1 }.AsSpan().ShouldAllBe(x => x != Known.One)).ShouldBe("x != Known.One");
    }

    [Fact]
    public void ShowsTheExpressionWhenThePredicateIsNotALambda()
    {
        Expression<Func<int, bool>> isBig = x => x > 5;

        ConditionIn(() => new[] { 1 }.ShouldContain(isBig)).ShouldBe("(x > 5)");
        ConditionIn(() => new[] { 1 }.ShouldAllBe(isBig)).ShouldBe("(x > 5)");
        ConditionIn(() => new[] { 9 }.ShouldNotContain(isBig)).ShouldBe("(x > 5)");
    }

    [Fact]
    public void AnExpressionNamesCapturedVariablesTypesAndMembers()
    {
        var limit = 5;
        Expression<Func<object, bool>> isLongText = o => o is string && o.ToString()!.Length > limit;

        ConditionIn(() => new object[] { 1 }.ShouldContain(isLongText)).ShouldBe("((o Is String) && (o.ToString().Length > limit))");
        ConditionIn(() => new object[] { 1 }.ShouldAllBe(isLongText)).ShouldBe("((o Is String) && (o.ToString().Length > limit))");
    }

    [Fact]
    public void ACustomAssertionNeedNotPassTheSourceOn()
    {
        ConditionIn(() => new[] { 1 }.ShouldHaveOne(x => x > 5)).ShouldBe("(x > 5)");
        ConditionIn(() => new[] { 1 }.ShouldHaveOneAsWritten(x => x != Known.One)).ShouldBe("x != Known.One");
    }

    // The line after "the condition".
    private static string ConditionIn(Action assertion)
    {
        var lines = Should.Throw<ShouldAssertException>(assertion).Message.Replace("\r\n", "\n").Split('\n');
        return lines[Array.FindIndex(lines, l => l.EndsWith("the condition", StringComparison.Ordinal)) + 1];
    }

    private enum Colour
    {
        Red,
        Blue
    }

    private static class Known
    {
        public static int One => 1;
    }
}

file static class CustomAssertions
{
    public static void ShouldHaveOne<T>(this IEnumerable<T> actual, Expression<Func<T, bool>> predicate, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        actual.ShouldContain(predicate, customMessage, actualExpression);

    public static void ShouldHaveOneAsWritten<T>(this IEnumerable<T> actual, Expression<Func<T, bool>> predicate, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null,
        [CallerArgumentExpression(nameof(predicate))] string? predicateExpression = null) =>
        actual.ShouldContain(predicate, customMessage, actualExpression, predicateExpression);
}
