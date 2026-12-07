using System.ComponentModel;
using JetBrains.Annotations;

namespace Shouldly;

/// <summary>
/// Extension methods for equality assertions on small and unsigned integer types, so an int literal works as the expected value
/// </summary>
// The generic ShouldBe<T>(T?, T?) infers T from both the actual and the expected value, so
// `byte b = 5; b.ShouldBe(5);` infers int and rejects the byte receiver (CS1929). With a
// non-generic overload nothing is inferred, and an in-range constant converts to the declared type.
// These are in their own class so that a fully qualified ShouldBeTestExtensions.ShouldBe(someByte, 5)
// keeps binding to ShouldBe<int> instead of becoming ambiguous.
[DebuggerStepThrough]
[ShouldlyMethods]
[EditorBrowsable(EditorBrowsableState.Never)]
public static partial class ShouldBeIntegerTestExtensions
{
    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    public static void ShouldBe(this byte actual, byte expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<byte>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:notnull => halt;actual:notnull,expected:null => halt")]
    public static void ShouldBe([NotNullIfNotNull(nameof(expected))] this byte? actual, [NotNullIfNotNull(nameof(actual))] byte? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<byte?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    public static void ShouldBe(this sbyte actual, sbyte expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<sbyte>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:notnull => halt;actual:notnull,expected:null => halt")]
    public static void ShouldBe([NotNullIfNotNull(nameof(expected))] this sbyte? actual, [NotNullIfNotNull(nameof(actual))] sbyte? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<sbyte?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    public static void ShouldBe(this short actual, short expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<short>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:notnull => halt;actual:notnull,expected:null => halt")]
    public static void ShouldBe([NotNullIfNotNull(nameof(expected))] this short? actual, [NotNullIfNotNull(nameof(actual))] short? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<short?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    public static void ShouldBe(this ushort actual, ushort expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<ushort>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:notnull => halt;actual:notnull,expected:null => halt")]
    public static void ShouldBe([NotNullIfNotNull(nameof(expected))] this ushort? actual, [NotNullIfNotNull(nameof(actual))] ushort? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<ushort?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    public static void ShouldBe(this uint actual, uint expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<uint>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:notnull => halt;actual:notnull,expected:null => halt")]
    public static void ShouldBe([NotNullIfNotNull(nameof(expected))] this uint? actual, [NotNullIfNotNull(nameof(actual))] uint? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<uint?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    public static void ShouldBe(this ulong actual, ulong expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<ulong>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:notnull => halt;actual:notnull,expected:null => halt")]
    public static void ShouldBe([NotNullIfNotNull(nameof(expected))] this ulong? actual, [NotNullIfNotNull(nameof(actual))] ulong? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<ulong?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    public static void ShouldBe(this nuint actual, nuint expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<nuint>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:notnull => halt;actual:notnull,expected:null => halt")]
    public static void ShouldBe([NotNullIfNotNull(nameof(expected))] this nuint? actual, [NotNullIfNotNull(nameof(actual))] nuint? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldBe<nuint?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    public static void ShouldNotBe(this byte actual, byte expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<byte>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:null => halt")]
    public static void ShouldNotBe(this byte? actual, byte? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<byte?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    public static void ShouldNotBe(this sbyte actual, sbyte expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<sbyte>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:null => halt")]
    public static void ShouldNotBe(this sbyte? actual, sbyte? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<sbyte?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    public static void ShouldNotBe(this short actual, short expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<short>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:null => halt")]
    public static void ShouldNotBe(this short? actual, short? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<short?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    public static void ShouldNotBe(this ushort actual, ushort expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<ushort>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:null => halt")]
    public static void ShouldNotBe(this ushort? actual, ushort? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<ushort?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    public static void ShouldNotBe(this uint actual, uint expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<uint>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:null => halt")]
    public static void ShouldNotBe(this uint? actual, uint? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<uint?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    public static void ShouldNotBe(this ulong actual, ulong expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<ulong>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:null => halt")]
    public static void ShouldNotBe(this ulong? actual, ulong? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<ulong?>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    public static void ShouldNotBe(this nuint actual, nuint expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<nuint>(actual, expected, customMessage, actualExpression);

    /// <summary>
    /// Asserts that an actual value is not equal to the expected value
    /// </summary>
    [ContractAnnotation("actual:null,expected:null => halt")]
    public static void ShouldNotBe(this nuint? actual, nuint? expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        ShouldBeTestExtensions.ShouldNotBe<nuint?>(actual, expected, customMessage, actualExpression);
}
