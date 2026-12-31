namespace Shouldly.Tests.ShouldBe.EnumerableType;

public class MemoryReadOnlyMemoryScenario
{
    [Fact]
    public void MemoryShouldBeReadOnlyMemoryShouldPass()
    {
        Memory<int> actual = new[] { 1, 2, 3 };
        ReadOnlyMemory<int> expected = new[] { 1, 2, 3 };

        actual.ShouldBe(expected);
    }

    [Fact]
    public void MemoryShouldBeReadOnlyMemoryShouldFail()
    {
        Memory<int> actual = new[] { 1, 99, 3 };
        ReadOnlyMemory<int> expected = new[] { 1, 2, 3 };

        Verify.ShouldFail(() =>
            actual.ShouldBe(expected, "Some additional context"));
    }

    [Fact]
    public void MemoryShouldNotBeReadOnlyMemoryShouldPass()
    {
        Memory<int> actual = new[] { 1, 2, 3 };
        ReadOnlyMemory<int> expected = new[] { 1, 2, 4 };

        actual.ShouldNotBe(expected);
    }

    [Fact]
    public void MemoryShouldNotBeReadOnlyMemoryShouldFail()
    {
        Memory<int> actual = new[] { 1, 2, 3 };
        ReadOnlyMemory<int> expected = new[] { 1, 2, 3 };

        Verify.ShouldFail(() =>
            actual.ShouldNotBe(expected, "Some additional context"));
    }
}
