namespace Shouldly.Analyzers.Tests;

using Verify = Verify<NeverFailsAnalyzer>;

public class NeverFailsTests
{
    [Theory]
    [InlineData("{|SHLDLY0008:5.ShouldNotBeSameAs|}(5);")]
    [InlineData("{|SHLDLY0008:((object)names).ShouldNotBeSameAs|}(5);")]
    [InlineData("{|SHLDLY0008:DateTime.Now.ShouldNotBeSameAs|}(DateTime.Now);")]
    [InlineData("{|SHLDLY0008:known.ShouldNotBeOfType<IDisposable>|}();")]
    [InlineData("{|SHLDLY0008:known.ShouldNotBeOfType<System.IO.Stream>|}();")]
    [InlineData("{|SHLDLY0008:known.ShouldNotBeOfType|}(typeof(IDisposable));")]
    public Task ReportsAnAssertionThatAlwaysPasses(string statement) => Verify.Statements(statement);

    [Theory]
    [InlineData("5.ShouldNotBe(5);")]
    [InlineData("known.ShouldNotBeSameAs(person);")]
    [InlineData("number.ShouldNotBeSameAs(null);")]
    [InlineData("known.ShouldNotBeOfType<Person>();")]
    [InlineData("known.ShouldNotBeOfType(known.GetType());")]
    [InlineData("known.ShouldNotBeAssignableTo<IDisposable>();")]
    public Task IgnoresOneThatCanFail(string statement) => Verify.Statements(statement);

    [Fact]
    public Task IgnoresATypeParameter() => Verify.Code(
        """
        using Shouldly;

        public class Tests
        {
            public void Test<T>(object value, T other)
            {
                value.ShouldNotBeOfType<T>();
                other.ShouldNotBeSameAs(value);
            }
        }
        """);
}
