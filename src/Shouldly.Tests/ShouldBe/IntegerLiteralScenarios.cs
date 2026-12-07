namespace Shouldly.Tests.ShouldBe;

// C# has no literal for these integer types, so the expected value below is an int constant.
// With only the generic ShouldBe<T>(T?, T?) these calls infer T as int and do not compile.
public class IntegerLiteralScenarios
{
    [Fact]
    public void LiteralsShouldPass()
    {
        byte b = 5;
        sbyte sb = -5;
        short s = 5;
        ushort us = 5;
        uint u = 5;
        ulong ul = 5;
        nuint nu = 5;

        b.ShouldBe(5);
        sb.ShouldBe(-5);
        s.ShouldBe(5);
        us.ShouldBe(5);
        u.ShouldBe(5);
        ul.ShouldBe(5);
        nu.ShouldBe(5);

        b.ShouldNotBe(6);
        sb.ShouldNotBe(5);
        s.ShouldNotBe(6);
        us.ShouldNotBe(6);
        u.ShouldNotBe(6);
        ul.ShouldNotBe(6);
        nu.ShouldNotBe(6);
    }

    [Fact]
    public void NullableLiteralsShouldPass()
    {
        byte? b = 5;
        sbyte? sb = -5;
        short? s = 5;
        ushort? us = 5;
        uint? u = 5;
        ulong? ul = 5;
        nuint? nu = 5;

        b.ShouldBe(5);
        sb.ShouldBe(-5);
        s.ShouldBe(5);
        us.ShouldBe(5);
        u.ShouldBe(5);
        ul.ShouldBe(5);
        nu.ShouldBe(5);

        b.ShouldNotBe(6);
        sb.ShouldNotBe(5);
        s.ShouldNotBe(6);
        us.ShouldNotBe(6);
        u.ShouldNotBe(6);
        ul.ShouldNotBe(6);
        nu.ShouldNotBe(6);
    }

    [Fact]
    public void NullShouldPass()
    {
        byte? none = null;
        byte? some = 5;

        none.ShouldBe(null);
        none.ShouldNotBe(5);
        some.ShouldNotBe(null);
    }

    [Fact]
    public void ConstantsAndTypedValuesShouldPass()
    {
        const int expected = 255;
        byte b = 255;
        byte same = 255;
        ulong ul = 5;

        b.ShouldBe(expected);
        b.ShouldBe(same);
        b.ShouldBe(byte.MaxValue, "Some additional context");
        ul.ShouldBe(5L);
    }

    [Fact]
    public void ByteShouldFail()
    {
        byte red = 254;
        Verify.ShouldFail(() =>
            red.ShouldBe(255, "Some additional context"));
    }

    [Fact]
    public void NullableUIntShouldFail()
    {
        uint? count = null;
        Verify.ShouldFail(() =>
            count.ShouldBe(1));
    }

    [Fact]
    public void ShortShouldNotBeShouldFail()
    {
        short value = 5;
        Verify.ShouldFail(() =>
            value.ShouldNotBe(5, "Some additional context"));
    }

    [Fact]
    public void NullableULongShouldNotBeShouldFail()
    {
        ulong? value = 5;
        Verify.ShouldFail(() =>
            value.ShouldNotBe(5));
    }
}
