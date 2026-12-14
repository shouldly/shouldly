using Shouldly;
using Xunit;

namespace LangVersionCompatTests;

/// <summary>
/// <c>ShouldAllSatisfy</c> has a second overload taking <c>Func&lt;T, Task&gt;</c>, which is a compile error to call so that an async condition can't run unobserved. This guards that synchronous conditions still bind to <c>Action&lt;T&gt;</c> under <c>LangVersion 12</c>: compiling this file is the test, and the assertions confirm each condition ran.
/// </summary>
public class ShouldAllSatisfyConditionTests
{
    private readonly List<int> _seen = new();

    [Fact]
    public void Expression_condition_binds_to_the_synchronous_overload()
    {
        new[] { 1, 2 }.ShouldAllSatisfy(x => Check(x));

        _seen.ShouldBe(new[] { 1, 2 });
    }

    [Fact]
    public void Block_condition_binds_to_the_synchronous_overload()
    {
        new[] { 1, 2 }.ShouldAllSatisfy(x =>
        {
            Check(x);
        }, "every number should be checked");

        _seen.ShouldBe(new[] { 1, 2 });
    }

    [Fact]
    public void Condition_whose_expression_has_a_value_binds_to_the_synchronous_overload()
    {
        var unique = new HashSet<int>();

        new[] { 1, 2 }.ShouldAllSatisfy(x => unique.Add(x));

        unique.ShouldBe(new[] { 1, 2 }, ignoreOrder: true);
    }

    [Fact]
    public void Method_group_condition_binds_to_the_synchronous_overload()
    {
        new[] { 1, 2 }.ShouldAllSatisfy(Check);

        _seen.ShouldBe(new[] { 1, 2 });
    }

    [Fact]
    public void Failing_condition_fails_the_assertion()
    {
        Should.Throw<ShouldAssertException>(() => new[] { 1, 2 }.ShouldAllSatisfy(x => x.ShouldBe(1)))
            .Message.ShouldContain("Element [1]");
    }

    private void Check(int x) => _seen.Add(x);
}