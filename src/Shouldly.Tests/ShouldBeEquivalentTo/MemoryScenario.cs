using System.Buffers;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class MemoryScenario
{
    [Fact]
    public void ShouldPassForEquivalentMemories()
    {
        new Memory<int>([1, 2, 3]).ShouldBeEquivalentTo(new Memory<int>([1, 2, 3]));
        new ReadOnlyMemory<int>([1, 2, 3]).ShouldBeEquivalentTo(new ReadOnlyMemory<int>([1, 2, 3]));
        new Memory<int>([1, 2, 3]).ShouldBeEquivalentTo(new ReadOnlyMemory<int>([1, 2, 3]));
        new ReadOnlyMemory<int>([1, 2, 3]).ShouldBeEquivalentTo(new Memory<int>([1, 2, 3]));
    }

    [Fact]
    public void ShouldPassWhenComparedAgainstStandardCollections()
    {
        new ReadOnlyMemory<int>([1, 2]).ShouldBeEquivalentTo(new[] { 1, 2 });
        new[] { 1, 2 }.ShouldBeEquivalentTo(new ReadOnlyMemory<int>([1, 2]));
        new Memory<int>([1, 2]).ShouldBeEquivalentTo(new List<int> { 1, 2 });
        new List<int> { 1, 2 }.ShouldBeEquivalentTo(new Memory<int>([1, 2]));
        new ReadOnlyMemory<int>([2, 1]).ShouldBeEquivalentTo(new HashSet<int> { 1, 2 });
        new HashSet<int> { 2, 1 }.ShouldBeEquivalentTo(new ReadOnlyMemory<int>([1, 2]));
    }

    [Fact]
    public void ShouldPassForCrossTypeNumericElements()
    {
        new ReadOnlyMemory<int>([1, 2]).ShouldBeEquivalentTo(new long[] { 1L, 2L });
        new long[] { 1L, 2L }.ShouldBeEquivalentTo(new ReadOnlyMemory<int>([1, 2]));
    }

    [Fact]
    public void ShouldTreatReadOnlyMemoryOfCharAsSequenceOfChars()
    {
        "abc".AsMemory().ShouldBeEquivalentTo("abc".AsMemory());
        "abc".AsMemory().ShouldBeEquivalentTo(new[] { 'a', 'b', 'c' });
        new[] { 'a', 'b', 'c' }.ShouldBeEquivalentTo("abc".AsMemory());

        // A string is a Leaf value, not a char collection — matching char[] vs string.
        Should.Throw<ShouldAssertException>(() => "abc".AsMemory().ShouldBeEquivalentTo("abc"));
        Should.Throw<ShouldAssertException>(() => "abc".ShouldBeEquivalentTo("abc".AsMemory()));
    }

    [Fact]
    public void ShouldTreatDefaultMemoryAsEmptyNotNull()
    {
        default(Memory<int>).ShouldBeEquivalentTo(Array.Empty<int>());
        default(ReadOnlyMemory<int>).ShouldBeEquivalentTo(ReadOnlyMemory<int>.Empty);
        default(ReadOnlySequence<byte>).ShouldBeEquivalentTo(Array.Empty<byte>());

        Should.Throw<ShouldAssertException>(() => default(ReadOnlyMemory<int>).ShouldBeEquivalentTo(null));
        Should.Throw<ShouldAssertException>(() => ((object?)null).ShouldBeEquivalentTo(default(ReadOnlyMemory<int>)));
    }

    [Fact]
    public void ShouldPassForReadOnlySequencesIncludingMultiSegmentAndSlices()
    {
        new ReadOnlySequence<byte>([1, 2, 3]).ShouldBeEquivalentTo(new ReadOnlySequence<byte>([1, 2, 3]));
        new ReadOnlySequence<byte>([1, 2, 3]).ShouldBeEquivalentTo(new byte[] { 1, 2, 3 });
        new byte[] { 1, 2, 3 }.ShouldBeEquivalentTo(new ReadOnlySequence<byte>([1, 2, 3]));
        new ReadOnlySequence<byte>([1, 2, 3]).ShouldBeEquivalentTo(new ReadOnlyMemory<byte>([1, 2, 3]));

        var multi = CreateMultiSegmentSequence<byte>([1, 2], [], [3, 4, 5]);
        multi.ShouldBeEquivalentTo(new byte[] { 1, 2, 3, 4, 5 });
        multi.ShouldBeEquivalentTo(new ReadOnlySequence<byte>([1, 2, 3, 4, 5]));
        multi.Slice(1, 3).ShouldBeEquivalentTo(new byte[] { 2, 3, 4 });
    }

    [Fact]
    public void ShouldCompareMemoryPropertiesInsideRecordsAndComplexObjects()
    {
        var actual = new Packet("hdr", new byte[] { 1, 2 }, new ReadOnlySequence<byte>([3, 4]));
        var expected = new Packet("hdr", new byte[] { 1, 2 }, CreateMultiSegmentSequence<byte>([3], [4]));

        actual.ShouldBeEquivalentTo(expected);

        var different = new Packet("hdr", new byte[] { 1, 9 }, new ReadOnlySequence<byte>([3, 4]));
        var ex = Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(different));
        ex.Message.ShouldContain("Payload");
        ex.Message.ShouldContain("Element [1]");
    }

    [Fact]
    public void ShouldHonourIgnoreOrderOption()
    {
        var options = new EquivalencyOptions { IgnoreOrder = true };

        new ReadOnlyMemory<int>([3, 1, 2]).ShouldBeEquivalentTo(new ReadOnlyMemory<int>([1, 2, 3]), options);
        new Memory<int>([3, 1, 2]).ShouldBeEquivalentTo(new[] { 1, 2, 3 }, options);
        CreateMultiSegmentSequence<byte>([3, 1], [2]).ShouldBeEquivalentTo(new byte[] { 1, 2, 3 }, options);

        Should.Throw<ShouldAssertException>(() =>
            new ReadOnlyMemory<int>([3, 1, 2]).ShouldBeEquivalentTo(new ReadOnlyMemory<int>([1, 2, 4]), options));
    }

    [Fact]
    public void ShouldFailWhenReadOnlyMemoryDiffers()
    {
        var subject = new ReadOnlyMemory<int>([1, 2, 6]);
        var expected = new ReadOnlyMemory<int>([1, 2, 3]);

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    [Fact]
    public void ShouldFailWhenReadOnlySequenceDiffers()
    {
        var subject = CreateMultiSegmentSequence<byte>([1, 2], [9]);
        var expected = new ReadOnlySequence<byte>([1, 2, 3]);

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    private static ReadOnlySequence<T> CreateMultiSegmentSequence<T>(params T[][] segments)
    {
        var first = new Segment<T>(segments[0]);
        var last = first;
        for (var i = 1; i < segments.Length; i++)
            last = last.Append(segments[i]);

        return new ReadOnlySequence<T>(first, 0, last, last.Memory.Length);
    }

    private sealed class Segment<T> : ReadOnlySequenceSegment<T>
    {
        public Segment(ReadOnlyMemory<T> memory) => Memory = memory;

        public Segment<T> Append(ReadOnlyMemory<T> memory)
        {
            var next = new Segment<T>(memory) { RunningIndex = RunningIndex + Memory.Length };
            Next = next;
            return next;
        }
    }

    private sealed record Packet(string Header, ReadOnlyMemory<byte> Payload, ReadOnlySequence<byte> Trailer);
}
