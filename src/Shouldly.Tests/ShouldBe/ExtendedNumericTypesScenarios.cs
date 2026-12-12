#if NET8_0_OR_GREATER

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// <see cref="Int128"/>, <see cref="UInt128"/>, <see cref="nint"/> and <see cref="nuint"/> are full built-in numeric
/// types in Shouldly: they compare losslessly across all numeric types without overflow or rounding, in
/// <c>ShouldBe</c>, membership assertions and <c>ShouldBeEquivalentTo</c>.
/// </summary>
[Collection(GlobalConfigCollection.Name)]
public class ExtendedNumericTypesScenarios
{
    public static TheoryData<object, object> EqualCrossTypePairs() => new()
    {
        { (Int128)42, 42 },
        { (Int128)42, 42L },
        { (Int128)42, 42UL },
        { (Int128)42, 42m },
        { (Int128)42, 42.0 },
        { (Int128)42, 42f },
        { (Int128)42, (Half)42 },
        { (Int128)42, (nint)42 },
        { (Int128)42, (nuint)42 },
        { (Int128)42, (UInt128)42 },
        { (UInt128)42, (byte)42 },
        { (UInt128)42, 42u },
        { (UInt128)42, 42.0 },
        { (nint)(-7), -7 },
        { (nint)(-7), -7L },
        { (nint)(-7), -7m },
        { (nint)(-7), -7.0 },
        { (nint)(-7), (Int128)(-7) },
        { (nuint)7, (ushort)7 },
        { (nuint)7, 7m },
        { (nuint)7, 7f },
        { (Int128)0, -0.0 },
        { (UInt128)0, -0.0 },
        { (nint)0, -0.0f },
        { (nuint)0, -0.0 },
        { (Int128)1, 1.00m },
        { (UInt128)1, 1.00m },
        { (nint)1, 1.00m },
        { (nuint)1, 1.00m },
        // Boundaries of decimal and 128-bit integers
        { (Int128)decimal.MaxValue, decimal.MaxValue },
        { (UInt128)decimal.MaxValue, decimal.MaxValue },
        { (Int128)decimal.MinValue, decimal.MinValue },
        { Int128.MaxValue, (UInt128)Int128.MaxValue },
        { (nint)int.MaxValue, int.MaxValue },
        { (nint)int.MinValue, int.MinValue },
        { (nuint)uint.MaxValue, uint.MaxValue },
        // Exact floating-point representations above decimal.MaxValue
        { (Int128)1 << 100, Math.Pow(2, 100) },
        { (UInt128)1 << 127, Math.Pow(2, 127) },
        { Int128.MinValue, -Math.Pow(2, 127) },
        { Int128.MinValue, -MathF.Pow(2, 127) },
        { ((UInt128)((1UL << 53) - 1)) << 75, Math.Pow(2, 128) - Math.Pow(2, 75) },
    };

    [Theory]
    [MemberData(nameof(EqualCrossTypePairs))]
    public void EqualValuesAcrossTypesMatchSymmetrically(object first, object second)
    {
        first.ShouldBe(second);
        second.ShouldBe(first);
        Should.Throw<ShouldAssertException>(() => first.ShouldNotBe(second));
        Should.Throw<ShouldAssertException>(() => second.ShouldNotBe(first));
        first.ShouldBeEquivalentTo(second);
        second.ShouldBeEquivalentTo(first);
    }

    public static TheoryData<object, object> DistinctCrossTypePairs() => new()
    {
        // Signed negative vs unsigned (no overflow or bitwise wrap)
        { (Int128)(-1), UInt128.MaxValue },
        { (Int128)(-1), (UInt128)1 },
        { (Int128)(-1), (nuint)1 },
        { (Int128)(-1), 1UL },
        { Int128.MinValue, (UInt128)1 << 127 },
        { Int128.MaxValue, UInt128.MaxValue },
        { (nint)(-1), nuint.MaxValue },
        { (nint)(-1), (nuint)1 },
        { (nint)(-1), (UInt128)1 },
        { -1, (UInt128)1 },
        { -1L, (nuint)1 },
        // Decimal boundaries and fractional decimals (no overflow)
        { (Int128)decimal.MaxValue + 1, decimal.MaxValue },
        { (UInt128)decimal.MaxValue + 1, decimal.MaxValue },
        { Int128.MaxValue, decimal.MaxValue },
        { UInt128.MaxValue, decimal.MaxValue },
        { (Int128)decimal.MinValue - 1, decimal.MinValue },
        { Int128.MinValue, decimal.MinValue },
        { (UInt128)0, -1m },
        { (Int128)1, 1.5m },
        { (UInt128)1, 1.5m },
        { (nint)1, 1.5m },
        { (nuint)1, 1.5m },
        // Lossless floating-point boundaries (rounding to double must not make distinct values equal)
        { Int128.MaxValue, (double)Int128.MaxValue },           // 2^127 - 1 vs 2^127
        { UInt128.MaxValue, (double)UInt128.MaxValue },         // 2^128 - 1 vs 2^128
        { Int128.MinValue + 1, (double)Int128.MinValue },       // -2^127 + 1 vs -2^127
        { ((Int128)1 << 100) + 1, Math.Pow(2, 100) },
        { ((UInt128)1 << 127) + 1, Math.Pow(2, 127) },
        { (((UInt128)((1UL << 53) - 1)) << 75) + 1, Math.Pow(2, 128) - Math.Pow(2, 75) },
        { (((UInt128)((1UL << 53) - 1)) << 75) - 1, Math.Pow(2, 128) - Math.Pow(2, 75) },
        { Int128.MinValue, -Math.Pow(2, 127) - Math.Pow(2, 75) },
        { (Int128)1, double.NaN },
        { (UInt128)1, double.PositiveInfinity },
        { (nint)(-1), double.NegativeInfinity },
        { (nuint)1, 1.5 },
    };

    [Theory]
    [MemberData(nameof(DistinctCrossTypePairs))]
    public void DistinctValuesAcrossTypesDoNotMatchSymmetrically(object first, object second)
    {
        first.ShouldNotBe(second);
        second.ShouldNotBe(first);
        Should.Throw<ShouldAssertException>(() => first.ShouldBe(second));
        Should.Throw<ShouldAssertException>(() => second.ShouldBe(first));
        Should.Throw<ShouldAssertException>(() => first.ShouldBeEquivalentTo(second));
        Should.Throw<ShouldAssertException>(() => second.ShouldBeEquivalentTo(first));
    }

    [Fact]
    public void DefaultToleranceAppliesWithFloatingPoint()
    {
        ShouldlyConfiguration.DefaultFloatingPointTolerance = 0.1;
        try
        {
            ((object)(Int128)10).ShouldBe(10.05);
            ((object)(UInt128)10).ShouldBe(10.05);
            ((object)(nint)10).ShouldBe(10.05);
            ((object)(nuint)10).ShouldBe(10.05);
            ((object)(Int128)10).ShouldNotBe(10.5);
        }
        finally
        {
            ShouldlyConfiguration.DefaultFloatingPointTolerance = 0.0;
        }
    }

    [Fact]
    public void SameTypeAndMembershipAssertionsWork()
    {
        ((Int128)5).ShouldBe((Int128)5);
        ((UInt128)5).ShouldBe((UInt128)5);
        ((nint)5).ShouldBe((nint)5);
        ((nuint)5).ShouldBe((nuint)5);

        new Int128[] { 1, 2, 3 }.ShouldBeUnique();
        new UInt128[] { 1, 2, 3 }.ShouldBeUnique();
        new nint[] { 1, 2, 3 }.ShouldBeUnique();
        new nuint[] { 1, 2, 3 }.ShouldBeUnique();

        new object[] { (Int128)1, (nint)2 }.ShouldContain(1L);
        new object[] { (UInt128)1, (nuint)2 }.ShouldContain(2);
    }
}

#endif
