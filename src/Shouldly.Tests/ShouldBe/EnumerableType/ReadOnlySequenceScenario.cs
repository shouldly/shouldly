using System.Buffers;

namespace Shouldly.Tests.ShouldBe.EnumerableType;

public class ReadOnlySequenceScenario
{
    [Fact]
    public void ShouldPass()
    {
        new ReadOnlySequence<byte>([1, 2, 3]).ShouldBe(new ReadOnlySequence<byte>([1, 2, 3]));
        ((object)new ReadOnlySequence<byte>([1, 2, 3])).ShouldBe(new byte[] { 1, 2, 3 });
        ((object)new ReadOnlySequence<byte>([1, 2, 3])).ShouldBe(new ReadOnlyMemory<byte>([1, 2, 3]));
        default(ReadOnlySequence<byte>).ShouldBe(default);

        var multi = CreateMultiSegmentSequence<byte>([1, 2], [], [3, 4]);
        multi.ShouldBe(new ReadOnlySequence<byte>([1, 2, 3, 4]));
        ((object)multi.Slice(1, 2)).ShouldBe(new byte[] { 2, 3 });
    }

    [Fact]
    public void ReadOnlySequenceScenarioShouldFail()
    {
        var foo = CreateMultiSegmentSequence<byte>([1, 2], [3]);
        var bar = new ReadOnlySequence<byte>([1, 2]);

        Verify.ShouldFail(() =>
            foo.ShouldBe(bar, "Some additional context"));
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
}
