namespace Shouldly.Tests.ShouldAllBeEqual;

public class ComparerScenario
{
    [Fact]
    public void ComparerEqualsShouldPass()
    {
        var elephant = new ComparableClass { Property = "Elephant", IgnoredProperty = "Duck" };
        var comparison = new[]
        {
            elephant,
            new ComparableClass { Property = "Elephant", IgnoredProperty = "Whale" }
        };

        comparison.ShouldAllBeEqual(new ComparableClassComparer()).ShouldBeSameAs(elephant);
    }

    [Fact]
    public void ComparerNotEqualsShouldFail()
    {
        // Each value is listed as first found, counting the elements the comparer finds equal to it.
        var names = new[] { "Homer", "HOMER", "Marge", "homer" };

        Verify.ShouldFail(() =>
            names.ShouldAllBeEqual(StringComparer.OrdinalIgnoreCase, "Some additional context"));
    }

    [Fact]
    public void AComparerIsUsedThroughItsHashCode()
    {
        var comparer = new HashCountingComparer();

        new[] { "a", "a" }.ShouldAllBeEqual(comparer);

        comparer.HashCodes.ShouldBeGreaterThan(0);
    }

    private sealed class HashCountingComparer : IEqualityComparer<string>
    {
        public int HashCodes { get; private set; }

        public bool Equals(string? x, string? y) => x == y;

        public int GetHashCode(string obj)
        {
            HashCodes++;
            return obj.GetHashCode();
        }
    }
}
