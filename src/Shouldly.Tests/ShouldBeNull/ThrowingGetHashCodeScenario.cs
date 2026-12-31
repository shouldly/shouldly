namespace Shouldly.Tests.ShouldBeNull;

// An object that doesn't override ToString is shown with its hash code. If its GetHashCode throws, the assertion
// should still fail with its own message (#621).
public class ThrowingGetHashCodeScenario
{
    [Fact]
    public void ShouldBeNullShouldFailWithItsOwnMessage()
    {
        var thread = new Thread();
        Verify.ShouldFail(() =>
            thread.ShouldBeNull("Some additional context"));
    }

    [Fact]
    public void ShouldBeShouldFailWithItsOwnMessage()
    {
        var thread = new Thread();
        var other = new Thread { Name = "Red" };
        Verify.ShouldFail(() =>
            thread.ShouldBe(other, "Some additional context"));
    }

    class Thread
    {
        public string? Name { get; set; }

        public override bool Equals(object? other) => other is Thread thread && Name == thread.Name;

        public override int GetHashCode() => Name!.GetHashCode();
    }
}
