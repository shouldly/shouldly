namespace Shouldly.Tests.ShouldThrowExactly;

public class FuncOfObjectScenario
{
    [Fact]
    public void ShouldPassWhenExactTypeIsThrown()
    {
        var expected = new ArgumentException();
        var func = new Func<object?>(() => throw expected);

        var ex = func.ShouldThrowExactly<ArgumentException>();

        ex.ShouldBeSameAs(expected);
    }

    [Fact]
    public void ShouldPassWhenExactTypeIsThrown_Static()
    {
        var ex = Should.ThrowExactly<ArgumentNullException>(() => new Person(null!));

        ex.ParamName.ShouldBe("name");
    }

    [Fact]
    [UseCulture("en-US")]
    public void DerivedExceptionShouldFail()
    {
        var func = new Func<object?>(() => throw new ArgumentNullException());
        Verify.ShouldFail(() =>
            func.ShouldThrowExactly<ArgumentException>("Some additional context"));
    }

    [Fact]
    [UseCulture("en-US")]
    public void DerivedExceptionShouldFail_Static()
    {
        var func = new Func<object?>(() => throw new ArgumentNullException());
        Verify.ShouldFail(() =>
            Should.ThrowExactly<ArgumentException>(func));
    }

    [Fact]
    public void NotThrowingShouldFail()
    {
        var func = new Func<object?>(() => 1);
        Verify.ShouldFail(() =>
            func.ShouldThrowExactly<NotImplementedException>("Some additional context"));
    }

    private class Person(string name)
    {
        public string Name { get; } = name ?? throw new ArgumentNullException(nameof(name));
    }
}
