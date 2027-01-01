using System.Linq.Expressions;

namespace Shouldly.Tests.ShouldContain;

/// <summary>
/// How a condition that isn't passed as a lambda, and so has no source text to show, names its members.
/// </summary>
public class StaticMemberScenario
{
    [Fact]
    public void NamesTheStaticPropertyWithoutReadingItAgain()
    {
        S.Reads = 0;
        Expression<Func<int, bool>> predicate = x => x != S.P;

        var failure = Should.Throw<ShouldAssertException>(() =>
            new[] { 1 }.ShouldContain(predicate));

        var message = failure.Message;
        S.Reads.ShouldBe(1);
        message.ShouldContain("(x != S.P)");
    }

    [Fact]
    public void NamesTheStaticField()
    {
        Expression<Func<string, bool>> predicate = x => x != string.Empty;

        var failure = Should.Throw<ShouldAssertException>(() =>
            new[] { "" }.ShouldAllBe(predicate));

        failure.Message.ShouldContain("(x != String.Empty)");
    }

    [Fact]
    public void NamesTheConstructedGenericType()
    {
        Expression<Func<Comparer<int>, bool>> predicate = x => x == Comparer<int>.Default;

        var failure = Should.Throw<ShouldAssertException>(() =>
            new[] { Comparer<int>.Default }.ShouldNotContain(predicate));

        failure.Message.ShouldContain("(x == Comparer<Int32>.Default)");
    }

    [Fact]
    public void LeavesInstanceAndCapturedMembersUnchanged()
    {
        var expected = 1;
        Expression<Func<string, bool>> predicate = x => x.Length == expected;

        var failure = Should.Throw<ShouldAssertException>(() =>
            new[] { "abc" }.ShouldContain(predicate));

        failure.Message.ShouldContain("(x.Length == expected)");
    }

    private static class S
    {
        public static int Reads { get; set; }

        public static int P
        {
            get
            {
                Reads++;
                return 1;
            }
        }
    }
}