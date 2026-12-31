namespace Shouldly.Internals;

/// <summary>
/// How Shouldly compares two numbers: which values are numbers, and when two of them are equal, whatever their types,
/// within <see cref="ShouldlyConfiguration.DefaultFloatingPointTolerance"/>. Equality and ShouldBeEquivalentTo both
/// ask it, so they give two numbers the same verdict. The conversion rules began as NUnit's <c>Numerics</c>.
/// </summary>
static class Numbers
{
    /// <summary>
    /// Whether <paramref name="value"/> is a number: a value of one of .NET's built-in numeric types (<c>nint</c>
    /// and <c>nuint</c> included, and on .NET 8+ <c>Half</c>, <c>Int128</c> and <c>UInt128</c>), and not a
    /// <c>char</c>, an enum or a <c>BigInteger</c>.
    /// </summary>
    public static bool IsNumber([NotNullWhen(true)] object? value)
    {
        return value is double or float or byte or sbyte or decimal or int or uint or long or ulong or short or ushort
            or nint or nuint
#if NET5_0_OR_GREATER
            or Half
#endif
#if NET8_0_OR_GREATER
            or Int128 or UInt128
#endif
            ;
    }

    /// <summary>
    /// Whether values of <paramref name="type"/> are compared within
    /// <see cref="ShouldlyConfiguration.DefaultFloatingPointTolerance"/>: the floating-point types. The BCL's own
    /// equality and hashing for such a type don't know the tolerance, so they can't stand in for Shouldly's, even
    /// while it is zero, as it can change after that is decided.
    /// </summary>
    public static bool HonoursDefaultTolerance(Type type) =>
        type == typeof(double) || type == typeof(float)
#if NET5_0_OR_GREATER
        || type == typeof(Half)
#endif
        ;

    /// <summary>
    /// Whether two numbers are equal, whatever their types. Floating-point values are compared within
    /// <see cref="ShouldlyConfiguration.DefaultFloatingPointTolerance"/>; everything else must match exactly.
    /// </summary>
    public static bool Equal(object expected, object actual)
    {
#if !NET8_0_OR_GREATER
        expected = WidenNativeInteger(expected);
        actual = WidenNativeInteger(actual);
#endif

        // A floating-point value compared with an integer or decimal, with no tolerance in effect, must hold exactly
        // the same value: converting either side to the other's type can round it and make distinct values equal
        // (#1427). Floating-point types widen into each other exactly, and integer types widen exactly too, so only
        // this mix needs the exact comparison.
        if (IsFloatingPoint(expected) != IsFloatingPoint(actual) &&
            !(ShouldlyConfiguration.DefaultFloatingPointTolerance > 0.0d))
        {
            return IsFloatingPoint(expected)
                ? FloatingPointEqualsExactly(expected, actual)
                : FloatingPointEqualsExactly(actual, expected);
        }

        if (expected is float expectedFloat && actual is float actualFloat)
            return Equal(expectedFloat, actualFloat);

        // Any other pair with a floating-point value in it is compared as doubles. A float widens to a double
        // exactly, as does a Half (which can't go through Convert, not being IConvertible, #1405), while narrowing
        // the other value to float would round it first: 16777217 would equal 16777216f.
        if (IsFloatingPoint(expected) || IsFloatingPoint(actual))
            return Equal(ToDouble(expected), ToDouble(actual));

#if NET8_0_OR_GREATER
        if (expected is decimal expectedDecimal)
            return actual is decimal actualDecimal
                ? expectedDecimal == actualDecimal
                : DecimalEqualsInteger(expectedDecimal, actual);

        if (actual is decimal actualDec)
            return DecimalEqualsInteger(actualDec, expected);

        return IntegersEqual(expected, actual);
#else
        if (expected is decimal || actual is decimal || MixesSignedWithUnsigned(expected, actual))
            return Convert.ToDecimal(expected) == Convert.ToDecimal(actual);

        if (expected is ulong || actual is ulong)
            return Convert.ToUInt64(expected) == Convert.ToUInt64(actual);

        if (expected is long || actual is long)
            return Convert.ToInt64(expected) == Convert.ToInt64(actual);

        if (expected is uint || actual is uint)
            return Convert.ToUInt32(expected) == Convert.ToUInt32(actual);

        return Convert.ToInt32(expected) == Convert.ToInt32(actual);
#endif
    }

    /// <summary>
    /// Whether two doubles are within <paramref name="tolerance"/> of each other, which takes the place of
    /// <see cref="ShouldlyConfiguration.DefaultFloatingPointTolerance"/>. Two NaNs are equal, and an infinity equals
    /// only an infinity of the same sign, whatever the tolerance.
    /// </summary>
    public static bool EqualWithin(double expected, double actual, double tolerance)
    {
        if (double.IsNaN(expected) && double.IsNaN(actual))
            return true;

        // Subtracting two infinite values gives NaN, and an infinity is beyond any finite value, however large the
        // tolerance, so infinities and NaN are compared directly.
        if (double.IsInfinity(expected) || double.IsInfinity(actual) || double.IsNaN(expected) || double.IsNaN(actual))
            return expected.Equals(actual);

        return Math.Abs(expected - actual) <= tolerance;
    }

    /// <summary>
    /// Whether two decimals are within <paramref name="tolerance"/> of each other.
    /// </summary>
    public static bool EqualWithin(decimal expected, decimal actual, decimal tolerance)
    {
        try
        {
            return Math.Abs(expected - actual) <= tolerance;
        }
        catch (OverflowException)
        {
            // The difference is larger than any decimal, so larger than any tolerance.
            return false;
        }
    }

    private static bool Equal(double expected, double actual)
    {
        var tolerance = ShouldlyConfiguration.DefaultFloatingPointTolerance;
        return tolerance > 0.0d
            ? EqualWithin(expected, actual, tolerance)
            : expected.Equals(actual);
    }

    private static bool Equal(float expected, float actual)
    {
        if (float.IsNaN(expected) && float.IsNaN(actual))
            return true;

        // Subtracting two infinite values gives NaN, and an infinity is beyond any finite value, however large the
        // tolerance, so infinities and NaN are compared directly.
        if (float.IsInfinity(expected) || float.IsInfinity(actual) || float.IsNaN(expected) || float.IsNaN(actual))
            return expected.Equals(actual);

        var tolerance = ShouldlyConfiguration.DefaultFloatingPointTolerance;
        return tolerance > 0.0d
            ? Math.Abs(expected - actual) <= tolerance
            : expected.Equals(actual);
    }

#if !NET8_0_OR_GREATER
    /// <summary>
    ///     True when one value is a <see cref="uint"/> or <see cref="ulong"/> and the other a signed integer. Neither
    ///     type holds both ranges, so converting a negative value to the unsigned type throws (#1426). Such pairs are
    ///     compared in <see cref="decimal"/> instead, which holds every value of both exactly (as ShouldBeEquivalentTo
    ///     does for mixed numeric types), so they stay exact. Smaller unsigned types already widen to
    ///     <see cref="int"/> or <see cref="long"/> alongside a signed value.
    /// </summary>
    private static bool MixesSignedWithUnsigned(object expected, object actual) =>
        (expected is uint or ulong && actual is sbyte or short or int or long) ||
        (actual is uint or ulong && expected is sbyte or short or int or long);

    /// <summary>
    ///     A <c>nint</c> as a <see cref="long"/> and a <c>nuint</c> as a <see cref="ulong"/>, which hold every value of
    ///     them. Neither is <see cref="IConvertible"/>, so they can't go through <see cref="Convert"/> themselves.
    /// </summary>
    private static object WidenNativeInteger(object value) =>
        value switch
        {
            nint signed => (long)signed,
            nuint unsigned => (ulong)unsigned,
            _ => value
        };
#endif

    private static bool IsFloatingPoint(object value) =>
        value is double or float
#if NET5_0_OR_GREATER
            or Half
#endif
            ;

    /// <summary>
    ///     Whether a floating-point value holds exactly the same value as an integer or decimal.
    /// </summary>
    private static bool FloatingPointEqualsExactly(object floatingPoint, object other)
    {
        var value = ToDouble(floatingPoint);
#if NET8_0_OR_GREATER
        if (other is decimal dec)
            return TryConvertToDecimalExactly(value, out var exactDecimal) && exactDecimal == dec;

        return DoubleEqualsIntegerExactly(value, other);
#else
        return TryConvertToDecimalExactly(value, out var exactDecimal) &&
               exactDecimal == Convert.ToDecimal(other);
#endif
    }

#if NET8_0_OR_GREATER
    private static bool IntegersEqual(object expected, object actual)
    {
        if (TryAsSignedInt128(expected, out var expectedSigned))
            return TryAsSignedInt128(actual, out var actualSigned)
                ? expectedSigned == actualSigned
                : expectedSigned >= 0 && (UInt128)expectedSigned == ToUnsignedInt128(actual);

        var expectedUnsigned = ToUnsignedInt128(expected);
        return TryAsSignedInt128(actual, out var actualS)
            ? actualS >= 0 && expectedUnsigned == (UInt128)actualS
            : expectedUnsigned == ToUnsignedInt128(actual);
    }

    // Every integer-valued decimal fits within ±(2^96 - 1), which widens losslessly to Int128.
    private static bool DecimalEqualsInteger(decimal dec, object integer)
    {
        if (decimal.Truncate(dec) != dec)
            return false;

        var asInt128 = (Int128)dec;
        return TryAsSignedInt128(integer, out var signed)
            ? asInt128 == signed
            : asInt128 >= 0 && (UInt128)asInt128 == ToUnsignedInt128(integer);
    }

    private static bool DoubleEqualsIntegerExactly(double value, object integer)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return false;

        if (value == 0.0d)
            return TryAsSignedInt128(integer, out var signedZero)
                ? signedZero == 0
                : ToUnsignedInt128(integer) == 0;

        // value = ±mantissa × 2^exponent, with mantissa odd.
        var bits = BitConverter.DoubleToInt64Bits(value);
        var biasedExponent = (int)((bits >> 52) & 0x7FF);
        var mantissa = (ulong)(bits & 0xFFFFFFFFFFFFFL);
        if (biasedExponent == 0)
            biasedExponent = 1;
        else
            mantissa |= 1UL << 52;
        var exponent = biasedExponent - 1075;

        var trailingZeros = System.Numerics.BitOperations.TrailingZeroCount(mantissa);
        mantissa >>= trailingZeros;
        exponent += trailingZeros;

        // An odd mantissa × 2^exponent is an integer iff exponent >= 0.
        if (exponent < 0)
            return false;

        // Magnitude needs (bits in mantissa + exponent) bits; UInt128 holds integers below 2^128.
        var mantissaBits = 64 - System.Numerics.BitOperations.LeadingZeroCount(mantissa);
        if (mantissaBits + exponent > 128)
            return false;

        var magnitude = ((UInt128)mantissa) << exponent;
        if (value < 0)
        {
            if (!TryAsSignedInt128(integer, out var signed) || signed >= 0)
                return false;

            // Compare magnitudes in UInt128 so Int128.MinValue (-2^127) never overflows negation.
            var signedMagnitude = (UInt128)(-(signed + 1)) + 1;
            return magnitude == signedMagnitude;
        }

        return TryAsSignedInt128(integer, out var s)
            ? s >= 0 && (UInt128)s == magnitude
            : ToUnsignedInt128(integer) == magnitude;
    }

    private static bool TryAsSignedInt128(object value, out Int128 result)
    {
        switch (value)
        {
            case sbyte v: result = v; return true;
            case short v: result = v; return true;
            case int v: result = v; return true;
            case long v: result = v; return true;
            case nint v: result = v; return true;
            case Int128 v: result = v; return true;
            default: result = 0; return false;
        }
    }

    private static UInt128 ToUnsignedInt128(object value) => value switch
    {
        byte v => v,
        ushort v => v,
        uint v => v,
        ulong v => v,
        nuint v => v,
        UInt128 v => v,
        _ => throw new UnreachableException()
    };
#endif

    /// <summary>
    ///     Converts a double to the decimal holding exactly the same value. Fails for NaN, infinities and values a
    ///     decimal can't represent exactly; <see cref="Convert.ToDecimal(double)"/> rounds to 15 significant digits
    ///     instead.
    /// </summary>
    private static bool TryConvertToDecimalExactly(double value, out decimal result)
    {
        result = 0m;
        if (double.IsNaN(value) || double.IsInfinity(value))
            return false;

        if (value == 0.0d)
            return true;

        // value = ±mantissa × 2^exponent
        var bits = BitConverter.DoubleToInt64Bits(value);
        var biasedExponent = (int)((bits >> 52) & 0x7FF);
        var mantissa = bits & 0xFFFFFFFFFFFFFL;
        if (biasedExponent == 0)
            biasedExponent = 1;
        else
            mantissa |= 1L << 52;
        var exponent = biasedExponent - 1075;

        while ((mantissa & 1) == 0)
        {
            mantissa >>= 1;
            exponent++;
        }

        decimal magnitude = mantissa;
        if (exponent >= 0)
        {
            // The value has (bits in mantissa + exponent) bits; a decimal holds integers below 2^96.
            var mantissaBits = 0;
            for (var m = mantissa; m != 0; m >>= 1)
                mantissaBits++;
            if (mantissaBits + exponent > 96)
                return false;

            for (var i = 0; i < exponent; i++)
                magnitude *= 2;
        }
        else
        {
            // mantissa (odd) × 2^-k = mantissa × 5^k / 10^k needs exactly k decimal places, and a decimal has at
            // most 28, with a 96-bit integer before scaling.
            var scale = -exponent;
            if (scale > 28)
                return false;

            for (var i = 0; i < scale; i++)
            {
                if (magnitude > decimal.MaxValue / 5)
                    return false;
                magnitude *= 5;
            }

            var parts = decimal.GetBits(magnitude);
            magnitude = new(parts[0], parts[1], parts[2], false, (byte)scale);
        }

        result = value < 0 ? -magnitude : magnitude;
        return true;
    }

    private static double ToDouble(object value) => value switch
    {
#if NET5_0_OR_GREATER
        Half half => (double)half,
#endif
#if NET8_0_OR_GREATER
        Int128 i128 => (double)i128,
        UInt128 u128 => (double)u128,
        nint ni => ni,
        nuint nui => nui,
#endif
        _ => Convert.ToDouble(value)
    };
}
