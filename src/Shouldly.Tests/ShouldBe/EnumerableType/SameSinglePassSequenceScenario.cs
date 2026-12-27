namespace Shouldly.Tests.ShouldBe.EnumerableType;

/// <summary>
/// A sequence that can be read only once, passed as both actual and expected, is read once: the assertion compares
/// it with itself rather than throwing from a second enumeration.
/// </summary>
public class SameSinglePassSequenceScenario
{
    [Fact]
    public void ShouldBePasses()
    {
        var sequence = new SinglePass<int>(1, 2);
        sequence.ShouldBe(sequence);

        sequence = new SinglePass<int>(1, 2);
        sequence.ShouldBe(sequence, ignoreOrder: true);

        sequence = new SinglePass<int>(1, 2);
        sequence.ShouldBe(sequence, EqualityComparer<int>.Default, ignoreOrder: true);

        var doubles = new SinglePass<double>(1.0, 2.0);
        doubles.ShouldBe(doubles, tolerance: 0.1, ignoreOrder: true);

        var strings = new SinglePass<string>("a", "b");
        strings.ShouldBe(strings, Case.Insensitive, ignoreOrder: true);
    }

    [Fact]
    public void ShouldNotBeFails()
    {
        var sequence = new SinglePass<int>(1, 2);
        Should.Throw<ShouldAssertException>(() => sequence.ShouldNotBe(sequence));

        sequence = new SinglePass<int>(1, 2);
        Should.Throw<ShouldAssertException>(() => sequence.ShouldNotBe(sequence, EqualityComparer<int>.Default));
    }

    [Fact]
    public void ShouldBeSubsetOfPasses()
    {
        var sequence = new SinglePass<int>(1, 2);
        sequence.ShouldBeSubsetOf(sequence);

        sequence = new SinglePass<int>(1, 2);
        sequence.ShouldBeSubsetOf(sequence, EqualityComparer<int>.Default);
    }
}
