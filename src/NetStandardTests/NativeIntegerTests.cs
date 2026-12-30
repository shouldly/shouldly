namespace NetStandardTests;

/// <summary>
/// <c>nint</c> and <c>nuint</c> are numbers in the netstandard2.0 build too: they are equal to the same value of any
/// other numeric type that build knows (#1543).
/// </summary>
public class NativeIntegerTests
{
    public static TheoryData<object, object> EqualPairs() => new()
    {
        { (nint)5, 5 },
        { (nint)5, (byte)5 },
        { (nint)5, 5u },
        { (nint)5, 5UL },
        { (nint)5, 5m },
        { (nint)5, 5f },
        { (nint)5, (nuint)5 },
        { (nint)(-7), -7L },
        { (nint)(-7), -7.0 },
        { nint.MinValue, (long)nint.MinValue },
        { (nuint)7, 7 },
        { (nuint)7, (ushort)7 },
        { (nuint)7, 7L },
        { (nuint)7, 7m },
        { (nuint)7, 7.0 },
        { nuint.MaxValue, (ulong)nuint.MaxValue },
    };

    [Theory]
    [MemberData(nameof(EqualPairs))]
    public void EqualsTheSameValueOfAnotherNumericType(object first, object second)
    {
        first.ShouldBe(second);
        second.ShouldBe(first);
        first.ShouldBeEquivalentTo(second);
        second.ShouldBeEquivalentTo(first);
        new[] { first }.ShouldContain(second);
    }

    public static TheoryData<object, object> DistinctPairs() => new()
    {
        { (nint)5, 6 },
        { (nint)(-1), nuint.MaxValue },
        { (nint)(-1), ulong.MaxValue },
        { (nuint)1, -1 },
        { (nint)1, 1.5m },
        { (nuint)1, 1.5 },
        { (nint)1, double.NaN },
        { (nint)5, "5" },
    };

    [Theory]
    [MemberData(nameof(DistinctPairs))]
    public void DoesNotEqualADifferentValue(object first, object second)
    {
        first.ShouldNotBe(second);
        second.ShouldNotBe(first);
        Should.Throw<ShouldAssertException>(() => first.ShouldBeEquivalentTo(second));
        Should.Throw<ShouldAssertException>(() => second.ShouldBeEquivalentTo(first));
    }

    [Fact]
    public void ComparesWithItsOwnType()
    {
        ((nint)5).ShouldBe(5);
        ((nuint)5).ShouldNotBe<nuint>(6);
        new nint[] { 1, 2, 3 }.ShouldBeUnique();
        Should.Throw<ShouldAssertException>(() => new nuint[] { 1, 2, 1 }.ShouldBeUnique());
    }
}
