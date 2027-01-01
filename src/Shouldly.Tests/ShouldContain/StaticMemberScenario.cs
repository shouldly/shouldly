namespace Shouldly.Tests.ShouldContain;

public class StaticMemberScenario
{
    [Fact]
    public void NamesTheStaticPropertyWithoutReadingItAgain()
    {
        S.Reads = 0;

        var failure = Should.Throw<ShouldAssertException>(() =>
            new[] { 1 }.ShouldContain(x => x != S.P));

        var message = failure.Message;
        S.Reads.ShouldBe(1);
        message.ShouldContain("(x != S.P)");
    }

    [Fact]
    public void NamesTheStaticField()
    {
        var failure = Should.Throw<ShouldAssertException>(() =>
            new[] { "" }.ShouldAllBe(x => x != string.Empty));

        failure.Message.ShouldContain("(x != String.Empty)");
    }

    [Fact]
    public void NamesTheConstructedGenericType()
    {
        var failure = Should.Throw<ShouldAssertException>(() =>
            new[] { Comparer<int>.Default }.ShouldNotContain(x => x == Comparer<int>.Default));

        failure.Message.ShouldContain("(x == Comparer<Int32>.Default)");
    }

    [Fact]
    public void LeavesInstanceAndCapturedMembersUnchanged()
    {
        var expected = 1;
        var failure = Should.Throw<ShouldAssertException>(() =>
            new[] { "abc" }.ShouldContain(x => x.Length == expected));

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