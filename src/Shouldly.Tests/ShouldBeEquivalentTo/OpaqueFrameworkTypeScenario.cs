using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Microsoft.Win32.SafeHandles;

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
    public void ShouldFailWhenComparingDistinctSafeHandles()
    {
        using var subject = new SafeFileHandle(new IntPtr(5), ownsHandle: false);
        using var expected = new SafeFileHandle(new IntPtr(6), ownsHandle: false);

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    [Fact]
    public void ShouldFailForHandlesOfAnyType()
    {
        using var waitA = new SafeWaitHandle(new IntPtr(5), ownsHandle: false);
        using var waitB = new SafeWaitHandle(new IntPtr(6), ownsHandle: false);
        AssertOpaque(waitA, waitB, "Microsoft.Win32.SafeHandles.SafeWaitHandle");
        Should.Throw<ShouldAssertException>(() => new { Handle = waitA }.ShouldBeEquivalentTo(new { Handle = waitB }))
            .Message.ShouldContain("Cannot compare members of");

        using var safeA = new UserSafeHandle(5);
        using var safeB = new UserSafeHandle(6);
        AssertOpaque(safeA, safeB, typeof(UserSafeHandle).FullName!);

        using var criticalA = new UserCriticalHandle(5);
        using var criticalB = new UserCriticalHandle(6);
        AssertOpaque(criticalA, criticalB, typeof(UserCriticalHandle).FullName!);
    }

    [Fact]
    public void ShouldPassWhenSameHandleIsCompared()
    {
        using var file = new SafeFileHandle(new IntPtr(5), ownsHandle: false);
        file.ShouldBeEquivalentTo(file);
        new { Handle = file }.ShouldBeEquivalentTo(new { Handle = file });

        using var safe = new UserSafeHandle(5);
        safe.ShouldBeEquivalentTo(safe);

        using var critical = new UserCriticalHandle(5);
        critical.ShouldBeEquivalentTo(critical);
    }

    [Fact]
    public void ShouldCompareHandlesByAnEqualityRule()
    {
        using var five = new UserSafeHandle(5);
        using var otherFive = new UserSafeHandle(5);
        using var six = new UserSafeHandle(6);
        var options = new EquivalencyOptions()
            .UseEquality<SafeHandle>((expected, actual) => expected.DangerousGetHandle() == actual.DangerousGetHandle());

        five.ShouldBeEquivalentTo(otherFive, options);
        Should.Throw<ShouldAssertException>(() => five.ShouldBeEquivalentTo(six, options));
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

    [Fact]
    public void ShouldFailWhenComparingDistinctXmlNodesOfTheSameShape()
    {
        static XmlDocument Xml(string xml)
        {
            var document = new XmlDocument();
            document.LoadXml(xml);
            return document;
        }

        var ex = Should.Throw<ShouldAssertException>(() =>
            Xml("<r>a</r>").ShouldBeEquivalentTo(Xml("<z>b</z>")));
        ex.Message.ShouldContain("Cannot compare members of");
        ex.Message.ShouldContain("System.Xml.XmlDocument");

        Should.Throw<ShouldAssertException>(() =>
            Xml("<r>a</r>").ShouldBe(Xml("<z>b</z>")));

        var same = Xml("<r>a</r>");
        same.ShouldBeEquivalentTo(same);

        var options = new EquivalencyOptions()
            .UseEquality<XmlNode>((expected, actual) => expected.OuterXml == actual.OuterXml);
        Xml("<r>a</r>").ShouldBeEquivalentTo(Xml("<r>a</r>"), options);
        Should.Throw<ShouldAssertException>(() =>
            Xml("<r>a</r>").ShouldBeEquivalentTo(Xml("<z>b</z>"), options));
    }

    private static void AssertOpaque(object actual, object expected, string expectedTypeName)
    {
        var ex = Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(expected));
        ex.Message.ShouldContain("Cannot compare members of");
        ex.Message.ShouldContain(expectedTypeName);
    }

    private sealed class UserSafeHandle : SafeHandle
    {
        public UserSafeHandle(int value)
            : base(IntPtr.Zero, ownsHandle: false) =>
            SetHandle(new(value));

        public override bool IsInvalid => handle == IntPtr.Zero;
        protected override bool ReleaseHandle() => true;
    }

    private sealed class UserCriticalHandle : CriticalHandle
    {
        public UserCriticalHandle(int value)
            : base(IntPtr.Zero) =>
            SetHandle(new(value));

        public override bool IsInvalid => handle == IntPtr.Zero;
        protected override bool ReleaseHandle() => true;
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
