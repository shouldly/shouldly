using System.Text;
using System.Text.RegularExpressions;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class OpaqueFrameworkTypeScenario
{
    [Fact]
    public void ShouldFailWhenComparingDistinctStringBuilders()
    {
        var subject = new StringBuilder("abc");
        var expected = new StringBuilder("xyz");

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    [Fact]
    public void ShouldFailEvenWhenDistinctStringBuildersHaveSameText()
    {
        var ex = Should.Throw<ShouldAssertException>(() =>
            new StringBuilder("abc").ShouldBeEquivalentTo(new StringBuilder("abc")));
        ex.Message.ShouldContain("Cannot compare members of");
        ex.Message.ShouldContain("System.Text.StringBuilder");
    }

    [Fact]
    public void ShouldPassWhenSameOpaqueInstanceIsCompared()
    {
        var sb = new StringBuilder("abc");
        sb.ShouldBeEquivalentTo(sb);
        new { Log = sb }.ShouldBeEquivalentTo(new { Log = sb });

        var regex = new Regex("abc");
        regex.ShouldBeEquivalentTo(regex);
    }

    [Fact]
    public void ShouldReportValueMismatchWhenOneSideIsNull()
    {
        var ex = Should.Throw<ShouldAssertException>(() =>
            ((StringBuilder?)null).ShouldBeEquivalentTo(new StringBuilder("abc")));
        ex.Message.ShouldNotContain("Cannot compare members of");
        ex.Message.ShouldContain("Expected value to be");
    }

    [Fact]
    public void ShouldFailForOtherOpaqueFrameworkTypes()
    {
        AssertOpaque(new Regex("abc"), new Regex("xyz"), "System.Text.RegularExpressions.Regex");

        var writerA = new StringWriter();
        writerA.Write("abc");
        var writerB = new StringWriter();
        writerB.Write("xyz");
        AssertOpaque(writerA, writerB, "System.IO.StringWriter");

        using var readerA = new StringReader("abc");
        using var readerB = new StringReader("xyz");
        AssertOpaque(readerA, readerB, "System.IO.StringReader");

        using var streamA = new MemoryStream([1, 2, 3]);
        using var streamB = new MemoryStream([4, 5, 6]);
        AssertOpaque(streamA, streamB, "System.IO.MemoryStream");

#if NET8_0_OR_GREATER
        using var contentA = new StringContent("abc");
        using var contentB = new StringContent("xyz");
        AssertOpaque(contentA, contentB, "System.Net.Http.StringContent");

        using var bytesA = new ByteArrayContent([1, 2, 3]);
        using var bytesB = new ByteArrayContent([4, 5, 6]);
        AssertOpaque(bytesA, bytesB, "System.Net.Http.ByteArrayContent");
#endif
    }

    [Fact]
    public void ShouldNotFoldOpaqueMemberGuidanceInsideTypeWithOwnEquals()
    {
        var actual = new Envelope(new StringBuilder("abc"), 1);
        var expected = new Envelope(new StringBuilder("xyz"), 2);

        var ex = Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(expected));
        ex.Message.ShouldContain("Cannot compare members of");
        ex.Message.ShouldContain("System.Text.StringBuilder");
        ex.Message.ShouldNotContain("they differ at");
    }

    private static void AssertOpaque(object actual, object expected, string expectedTypeName)
    {
        var ex = Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(expected));
        ex.Message.ShouldContain("Cannot compare members of");
        ex.Message.ShouldContain(expectedTypeName);
    }

    private sealed class Envelope(StringBuilder notes, int weight)
    {
        public StringBuilder Notes { get; } = notes;
        public int Weight { get; } = weight;

        public override bool Equals(object? obj) => obj is Envelope other && Weight == other.Weight;
        public override int GetHashCode() => Weight;
        public override string ToString() => $"{Weight} kg";
    }
}
