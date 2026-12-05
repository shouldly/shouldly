using System.Numerics;
#if NET8_0_OR_GREATER
using System.Text.Json;
#endif

namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class ExplanationScenario
{
    [Fact]
    public void BigIntegerVersusIntShouldExplainDifferentTypes()
    {
        object actual = new BigInteger(1);

        Verify.ShouldFail(() =>
            actual.ShouldBeEquivalentTo(1));
    }

    [Fact]
    public void DecimalVersusDoubleShouldExplainExactNumericDifference()
    {
        object actual = 0.1m;

        Verify.ShouldFail(() =>
            actual.ShouldBeEquivalentTo(0.1));
    }

#if NET8_0_OR_GREATER
    [Fact]
    public void JsonNullVersusNullShouldExplainNonNullActual()
    {
        object actual = JsonDocument.Parse("null").RootElement.Clone();

        Verify.ShouldFail(() =>
            actual.ShouldBeEquivalentTo(null));
    }

    [Fact]
    public void NullVersusJsonNullShouldExplainNonNullExpected()
    {
        object? actual = null;

        Verify.ShouldFail(() =>
            actual.ShouldBeEquivalentTo(JsonDocument.Parse("null").RootElement.Clone()));
    }
#endif
}
