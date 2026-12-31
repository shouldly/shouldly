namespace Shouldly.Tests.TestHelpers;

// AsyncLocal-backed, as MaxEnumerableItemsInMessages is (see MaxEnumerableItemsScope).
static class MaxEquivalencyDifferencesScope
{
    public static IDisposable Of(int value)
    {
        var previous = ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages;
        ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages = value;
        return new Restore(previous);
    }

    private sealed class Restore(int previous) : IDisposable
    {
        public void Dispose() => ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages = previous;
    }
}
