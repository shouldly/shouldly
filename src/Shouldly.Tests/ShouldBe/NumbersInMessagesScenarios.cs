using System.Numerics;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// A number in a failure message reads as it would in C#, whatever the current culture.
/// </summary>
public class NumbersInMessagesScenarios
{
    [Fact]
    [UseCulture("de-DE")]
    public void ADecimalPointIsNotWrittenAsAComma()
    {
        var numbers = new object[] { 1.5d, 2.5f, 3.5m };

        MessageOf(() => numbers.ShouldBe([1.5d, 2.5f, 4.5m]))
            .ShouldBe(
                """
                numbers
                    should be
                [1.5d, 2.5f, 4.5m]
                    but was
                [1.5d, 2.5f, 3.5m]
                    difference
                [1.5d, 2.5f, *3.5m*]
                """, StringCompareShould.IgnoreLineEndings);
    }

    // Swedish writes a minus sign (U+2212), and Arabic puts a mark before a hyphen.
    [Fact]
    [UseCulture("sv-SE")]
    public void ANegativeNumberHasAHyphenInSwedish() => NegativeNumbersHaveAHyphen();

    [Fact]
    [UseCulture("ar-SA")]
    public void ANegativeNumberHasAHyphenInArabic() => NegativeNumbersHaveAHyphen();

    private static void NegativeNumbersHaveAHyphen()
    {
        var numbers = new object[] { -1, -2L, -3.5d, new BigInteger(-4) };

        MessageOf(() => numbers.ShouldBeNull())
            .ShouldEndWith("[-1, -2L, -3.5d, -4]");
    }

    [Fact]
    [UseCulture("de-DE")]
    public void ALiteralIsRecognisedAsTheActualValue() =>
        MessageOf(() => 3.14d.ShouldBe(2d))
            .ShouldBe(
                """
                3.14d
                    should be
                2d
                    but was not
                """, StringCompareShould.IgnoreLineEndings);

    [Fact]
    [UseCulture("de-DE")]
    public void ANumberInAPredicateReadsAsInCSharp()
    {
        var numbers = new[] { 1d };
        System.Linq.Expressions.Expression<Func<double, bool>> isLarge = x => x > 1.5;

        MessageOf(() => numbers.ShouldContain(isLarge)).ShouldContain("(x > 1.5)");
    }

    [Fact]
    [UseCulture("de-DE")]
    public void TheEndsOfARangeReadAsInCSharp() =>
        MessageOf(() => 1.5d.ShouldBeInRange(1.6d, 1.7d)).ShouldContain("{ from = 1.6d, to = 1.7d }");

    [Fact]
    [UseCulture("de-DE")]
    public void AnOutOfOrderItemReadsAsInCSharp()
    {
        var numbers = new[] { 1.5d, 1.4d };

        MessageOf(() => numbers.ShouldBeInOrder()).ShouldEndWith("1.4d");
    }

    [Fact]
    [UseCulture("sv-SE")]
    public void NumbersThatReadTheSameAreStillExplained()
    {
        object actual = new BigInteger(-5);

        MessageOf(() => actual.ShouldBe(-5L))
            .ShouldEndWith("but they are different types (expected System.Int64, actual System.Numerics.BigInteger)");
    }

    [Fact]
    public void NaNAndInfinitiesReadAsTheirConstants()
    {
        var numbers = new object[]
        {
            double.NaN, double.PositiveInfinity, double.NegativeInfinity,
            float.NaN, float.PositiveInfinity, float.NegativeInfinity
        };

        MessageOf(() => numbers.ShouldBeNull())
            .ShouldEndWith("[double.NaN, double.PositiveInfinity, double.NegativeInfinity, float.NaN, float.PositiveInfinity, float.NegativeInfinity]");
    }

#if NET5_0_OR_GREATER
    [Fact]
    public void HalfNaNAndInfinitiesReadAsTheirConstants()
    {
        var numbers = new[] { Half.NaN, Half.PositiveInfinity, Half.NegativeInfinity };

        MessageOf(() => numbers.ShouldBeNull())
            .ShouldEndWith("[Half.NaN, Half.PositiveInfinity, Half.NegativeInfinity]");
    }
#endif

    // How a type of the user's own reads is up to it.
    [Fact]
    [UseCulture("de-DE")]
    public void AUsersOwnTypeKeepsItsCulture()
    {
        var price = new Price(1.5m);

        MessageOf(() => price.ShouldBeNull()).ShouldEndWith("EUR 1,5");
    }

    private static string MessageOf(Action failing) =>
        Should.Throw<ShouldAssertException>(failing).Message;

    private sealed class Price(decimal amount) : IFormattable
    {
        public override string ToString() => ToString(null, null);

        public string ToString(string? format, IFormatProvider? formatProvider) => "EUR " + amount.ToString(format, formatProvider);
    }
}
