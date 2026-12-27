namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// IEEE-754 NaN is unordered and has no sign: ordering, range and sign assertions must never let NaN pass
/// silently, even though .NET's <see cref="IComparable{T}.CompareTo"/> orders NaN below all other values.
/// </summary>
public class NaNOrderingAndSignScenarios
{
    [Fact]
    public void DoubleNaNFailsOrderingAssertions()
    {
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeGreaterThan(0.0));
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeGreaterThanOrEqualTo(0.0));
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeLessThan(0.0));
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeLessThanOrEqualTo(0.0));

        Should.Throw<ShouldAssertException>(() => 0.0.ShouldBeGreaterThan(double.NaN));
        Should.Throw<ShouldAssertException>(() => 0.0.ShouldBeGreaterThanOrEqualTo(double.NaN));
        Should.Throw<ShouldAssertException>(() => 0.0.ShouldBeLessThan(double.NaN));
        Should.Throw<ShouldAssertException>(() => 0.0.ShouldBeLessThanOrEqualTo(double.NaN));

        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeGreaterThan(double.NaN));
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeGreaterThanOrEqualTo(double.NaN));
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeLessThan(double.NaN));
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeLessThanOrEqualTo(double.NaN));

    }

    [Fact]
    public void FloatNaNFailsOrderingAssertions()
    {
        Should.Throw<ShouldAssertException>(() => float.NaN.ShouldBeGreaterThan(0f));
        Should.Throw<ShouldAssertException>(() => float.NaN.ShouldBeGreaterThanOrEqualTo(0f));
        Should.Throw<ShouldAssertException>(() => float.NaN.ShouldBeLessThan(0f));
        Should.Throw<ShouldAssertException>(() => float.NaN.ShouldBeLessThanOrEqualTo(0f));
        Should.Throw<ShouldAssertException>(() => 0f.ShouldBeGreaterThan(float.NaN));
        Should.Throw<ShouldAssertException>(() => 0f.ShouldBeGreaterThanOrEqualTo(float.NaN));
        Should.Throw<ShouldAssertException>(() => float.NaN.ShouldBeLessThanOrEqualTo(float.NaN));
    }

#if NET5_0_OR_GREATER
    [Fact]
    public void HalfNaNFailsOrderingAssertions()
    {
        var zero = (Half)0;
        Should.Throw<ShouldAssertException>(() => Half.NaN.ShouldBeGreaterThan(zero));
        Should.Throw<ShouldAssertException>(() => Half.NaN.ShouldBeGreaterThanOrEqualTo(zero));
        Should.Throw<ShouldAssertException>(() => Half.NaN.ShouldBeLessThan(zero));
        Should.Throw<ShouldAssertException>(() => Half.NaN.ShouldBeLessThanOrEqualTo(zero));
        Should.Throw<ShouldAssertException>(() => zero.ShouldBeGreaterThan(Half.NaN));
        Should.Throw<ShouldAssertException>(() => zero.ShouldBeGreaterThanOrEqualTo(Half.NaN));
        Should.Throw<ShouldAssertException>(() => Half.NaN.ShouldBeLessThanOrEqualTo(Half.NaN));
    }
#endif

    [Fact]
    public void NaNFailsRangeAssertions()
    {
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeInRange(0.0, 10.0));
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeInRange(double.NaN, 10.0));
        Should.Throw<ShouldAssertException>(() => 5.0.ShouldBeInRange(double.NaN, 10.0));
        Should.Throw<ShouldAssertException>(() => 5.0.ShouldBeInRange(0.0, double.NaN));

        Should.Throw<ShouldAssertException>(() => float.NaN.ShouldBeInRange(float.NaN, 10f));
        Should.Throw<ShouldAssertException>(() => 5f.ShouldBeInRange(float.NaN, 10f));

#if NET5_0_OR_GREATER
        Should.Throw<ShouldAssertException>(() => Half.NaN.ShouldBeInRange(Half.NaN, (Half)10));
        Should.Throw<ShouldAssertException>(() => ((Half)5).ShouldBeInRange(Half.NaN, (Half)10));
#endif

        double.NaN.ShouldNotBeInRange(0.0, 10.0);
        float.NaN.ShouldNotBeInRange(0f, 10f);
#if NET5_0_OR_GREATER
        Half.NaN.ShouldNotBeInRange((Half)0, (Half)10);
#endif
    }

    [Fact]
    public void NaNFailsSignAssertions()
    {
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBePositive());
        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeNegative());
        Should.Throw<ShouldAssertException>(() => float.NaN.ShouldBePositive());
        Should.Throw<ShouldAssertException>(() => float.NaN.ShouldBeNegative());
    }

    // Comparer<double>.Default puts NaN below every other value. Whoever passes a comparer has said how to order.
    [Fact]
    public void AComparerDecidesWhereNaNGoes()
    {
        var comparer = Comparer<double>.Default;
        double.NaN.ShouldBeLessThan(0.0, comparer);
        double.NaN.ShouldBeLessThanOrEqualTo(double.NaN, comparer);
        0.0.ShouldBeGreaterThan(double.NaN, comparer);
        double.NaN.ShouldBeGreaterThanOrEqualTo(double.NaN, comparer);

        Should.Throw<ShouldAssertException>(() => double.NaN.ShouldBeGreaterThan(0.0, comparer));
        Should.Throw<ShouldAssertException>(() => 0.0.ShouldBeLessThanOrEqualTo(double.NaN, comparer));
    }

    [Fact]
    public void ASequenceThatDotNetSortedIsInOrder()
    {
        double[] values = [2.0, double.NaN, 1.0];

        values.OrderBy(value => value).ShouldBeInOrder();
        values.OrderBy(value => value).ShouldBeInOrder(SortDirection.Ascending, Comparer<double>.Default);
        values.OrderByDescending(value => value).ShouldBeInOrder(SortDirection.Descending);
        new[] { float.NaN, 1f }.ShouldBeInOrder();
        new double?[] { null, double.NaN, 1.0 }.ShouldBeInOrder();

        Should.Throw<ShouldAssertException>(() => new[] { 1.0, double.NaN, 2.0 }.ShouldBeInOrder())
            .Message.ShouldContain("index 1");
        Should.Throw<ShouldAssertException>(() => new[] { double.NaN, 1.0 }.ShouldBeInOrder(SortDirection.Descending));
    }
}
