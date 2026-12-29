using System.Collections;

namespace Shouldly.EqualityRuleGeneration.Tests;

/// <summary>Rules that this project's own <c>ShouldlyEqualityRule</c> items name.</summary>
public class ProjectRuleScenarios
{
    static ProjectRuleScenarios() =>
        ShouldlyConfiguration.UseEquality<Text>((expected, actual) => expected.Value == actual.Value);

    [Fact]
    public void AnItemCanNameAMethodOfAnotherType()
    {
        new Temperature(20.1).ShouldBe(new Temperature(19.9));
        new Temperature(20.1).ShouldNotBe(new Temperature(21));
    }

    // The item for Label says that no two are equal. The rule above says otherwise, though Text is less specific.
    [Fact]
    public void ARuleRegisteredInCodeDecidesFirst()
    {
        new Label("a").ShouldBe(new Label("a"));
        new Label("a").ShouldNotBe(new Label("b"));
    }
}

public sealed class Temperature(double degrees)
{
    public double Degrees { get; } = degrees;
}

public static class TemperatureEquality
{
    public static bool SameWhenRounded(Temperature expected, Temperature actual) =>
        Math.Round(expected.Degrees) == Math.Round(actual.Degrees);
}

public abstract class Text(string value) : IEnumerable<char>
{
    public string Value { get; } = value;

    public IEnumerator<char> GetEnumerator() => Value.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class Label(string value) : Text(value)
{
    public static bool NeverEqual(Label expected, Label actual) => false;
}

