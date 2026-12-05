namespace Shouldly.Tests.ShouldNotBe;

public class EnumerableSymmetryScenario
{
    [Fact]
    public void HashSetWithCollectionExpressionCompilesAndWorks()
    {
        var hashSet = new HashSet<int> { 1, 2 };

        hashSet.ShouldNotBe([1, 3]);
        Should.Throw<ShouldAssertException>(() => hashSet.ShouldNotBe([2, 1]));
    }

    [Fact]
    public void IgnoreOrderShouldPassAndFail()
    {
        var numbers = new[] { 1, 2, 3 };

        numbers.ShouldNotBe([1, 2, 4], ignoreOrder: true);
        numbers.ShouldNotBe([3, 2, 1]);

        Verify.ShouldFail(() =>
            numbers.ShouldNotBe([3, 1, 2], ignoreOrder: true, "Some additional context"));
    }

    // The two matched, so the message has nothing to pair up, and asks the caller's comparer nothing more.
    [Fact]
    public void IgnoreOrderFailureDoesNotAskTheComparerAgain()
    {
        var comparer = new AsksEachPairOnce();

        var ex = Should.Throw<ShouldAssertException>(() =>
            new[] { 1, 2 }.ShouldNotBe([2, 1], comparer, ignoreOrder: true));

        ex.Message.ShouldContain("(using a custom comparer)");
    }

    private sealed class AsksEachPairOnce : IEqualityComparer<int>
    {
        private readonly HashSet<(int, int)> _asked = [];

        public bool Equals(int x, int y) =>
            _asked.Add((x, y)) ? x == y : throw new InvalidOperationException($"Asked about ({x}, {y}) twice.");

        public int GetHashCode(int obj) => obj;
    }

    [Fact]
    public void ComparerWithAndWithoutIgnoreOrder()
    {
        var words = new[] { "a", "b" };

        words.ShouldNotBe(["B", "A"], StringComparer.OrdinalIgnoreCase);
        words.ShouldNotBe(["A", "C"], StringComparer.OrdinalIgnoreCase, ignoreOrder: true);

        Should.Throw<ShouldAssertException>(() =>
            words.ShouldNotBe(["A", "B"], StringComparer.OrdinalIgnoreCase));

        Verify.ShouldFail(() =>
            words.ShouldNotBe(["B", "A"], StringComparer.OrdinalIgnoreCase, ignoreOrder: true, "Some additional context"));
    }

    [Fact]
    public void LazySequenceIsEnumeratedOnce()
    {
        var actual = new SinglePass<int>([1, 2, 3]);
        actual.ShouldNotBe([1, 2, 4]);

        var failingActual = new SinglePass<int>([1, 2, 3]);
        var failingExpected = new SinglePass<int>([3, 1, 2]);
        Should.Throw<ShouldAssertException>(() => failingActual.ShouldNotBe(failingExpected, ignoreOrder: true));
    }
}
