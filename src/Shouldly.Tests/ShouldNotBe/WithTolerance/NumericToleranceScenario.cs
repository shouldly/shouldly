namespace Shouldly.Tests.ShouldNotBe.WithTolerance;

public class NumericToleranceScenario
{
    [Fact]
    [UseCulture("en-US")]
    public void DoubleShouldFail()
    {
        const double value = 3.14;
        Verify.ShouldFail(() =>
            value.ShouldNotBe(3.15, 0.1, "Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void FloatShouldFail()
    {
        const float value = 3.14f;
        Verify.ShouldFail(() =>
            value.ShouldNotBe(3.15f, 0.1, "Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void DecimalShouldFail()
    {
        const decimal value = 3.14m;
        Verify.ShouldFail(() =>
            value.ShouldNotBe(3.15m, 0.1m, "Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void DoubleWithoutSourceUsesButWas()
    {
        using (ShouldlyConfiguration.DisableSourceInErrors())
        {
            var message = Should.Throw<ShouldAssertException>(() => 3.14d.ShouldNotBe(3.15d, 0.1d)).Message;
            message.ShouldContain("should not be within");
            message.ShouldEndWith("    but was");
        }
    }

    [Fact]
    public void ShouldPass()
    {
        3.14.ShouldNotBe(3.5, 0.1);
        3.14f.ShouldNotBe(3.5f, 0.1);
        3.14m.ShouldNotBe(3.5m, 0.1m);
    }
}
