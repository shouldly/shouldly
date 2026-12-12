namespace Shouldly.Tests.Dictionaries;

/// <summary>
/// Non-dictionary <see cref="IEnumerable{T}"/> of <see cref="KeyValuePair{TKey, TValue}"/> sequences match keys using
/// Shouldly's equality rules rather than BCL <see cref="EqualityComparer{T}.Default"/>.
/// </summary>
[Collection(GlobalConfigCollection.Name)]
public class NonDictionaryKeyEqualityScenarios
{
    [Fact]
    public void SequenceKeysCompareStructurally()
    {
        IEnumerable<KeyValuePair<int[], string>> pairs = [new([1, 2], "value")];

        pairs.ShouldContainKey([1, 2]);
        pairs.ShouldNotContainKey([1, 3]);
        pairs.ShouldContainKeyAndValue([1, 2], "value");
        pairs.ShouldNotContainValueForKey([1, 2], "other");

        Should.Throw<ShouldAssertException>(() => pairs.ShouldContainKey([1, 3]));
        Should.Throw<ShouldAssertException>(() => pairs.ShouldNotContainKey([1, 2]));
    }

    [Fact]
    public void CallsEqualsOnExpectedKeyRatherThanActualKey()
    {
        IEnumerable<KeyValuePair<Receiver, string>> pairs = [new(new Lenient(), "v")];

        Should.Throw<ShouldAssertException>(() => pairs.ShouldContainKey(new Strict()));
    }

    [Fact]
    public void FloatingPointKeysHonourDefaultTolerance()
    {
        IEnumerable<KeyValuePair<double, string>> pairs = [new(0.1 + 0.2, "v")];

        Should.Throw<ShouldAssertException>(() => pairs.ShouldContainKey(0.3));

        ShouldlyConfiguration.DefaultFloatingPointTolerance = 1e-9;
        try
        {
            pairs.ShouldContainKey(0.3);
            pairs.ShouldContainKeyAndValue(0.3, "v");
        }
        finally
        {
            ShouldlyConfiguration.DefaultFloatingPointTolerance = 0.0;
        }
    }

#if !NETFRAMEWORK
    [Fact]
    public void KeysHonourRegisteredEqualityRules()
    {
        IEnumerable<KeyValuePair<CaseInsensitiveKey, string>> pairs = [new(new("Alpha"), "v")];

        using (Shouldly.Internals.EqualityRules.RestoreAfterwards())
        {
            ShouldlyConfiguration.UseEquality<CaseInsensitiveKey>((expected, actual) =>
                string.Equals(expected.Text, actual.Text, StringComparison.OrdinalIgnoreCase));

            pairs.ShouldContainKey(new("alpha"));
            pairs.ShouldContainKeyAndValue(new("ALPHA"), "v");
        }
    }
#endif

    private sealed class CaseInsensitiveKey(string text)
    {
        public string Text { get; } = text;
    }
}
