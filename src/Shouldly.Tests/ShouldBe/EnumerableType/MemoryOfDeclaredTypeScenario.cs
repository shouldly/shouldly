namespace Shouldly.Tests.ShouldBe.EnumerableType;

/// <summary>
/// A memory's elements are compared as their declared type, here equal only through <see cref="IEquatable{T}"/> of
/// an interface, and its failure message judges them as the check did.
/// </summary>
public class MemoryOfDeclaredTypeScenario
{
    [Fact]
    public void MemoryOfDeclaredTypeScenarioShouldFail()
    {
        var actual = new Memory<IShape>([new Circle(1), new Circle(2)]);
        var expected = new Memory<IShape>([new Circle(1), new Circle(3)]);

        Verify.ShouldFail(() =>
            actual.ShouldBe(expected, "Some additional context"));
    }

    [Fact]
    public void ShouldPass() =>
        new ReadOnlyMemory<IShape>([new Circle(1)]).ShouldBe(new ReadOnlyMemory<IShape>([new Circle(1)]));

    public interface IShape : IEquatable<IShape>
    {
        int Radius { get; }
    }

#pragma warning disable CA1067 // Deliberately implements IEquatable<IShape> without overriding object.Equals.
    private sealed class Circle(int radius) : IShape
    {
        public int Radius => radius;

        public bool Equals(IShape? other) => other is not null && Radius == other.Radius;

        public override string ToString() => $"Circle {Radius}";
    }
#pragma warning restore CA1067
}
