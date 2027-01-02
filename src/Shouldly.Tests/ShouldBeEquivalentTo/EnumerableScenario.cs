using System.Reflection;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class EnumerableScenario
{
    [Fact]
    public void ShouldFailWhenListIsTooShort()
    {
        var subject = new[] { 1, 2, 3, 4 };
        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(new[] { 1, 2, 3, 4, 5 }, "Some additional context"));
    }

    [Fact]
    public void ShouldFailWhenListIsTooLong()
    {
        var subject = new[] { 1, 2, 3, 4, 5, 6 };
        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(new[] { 1, 2, 3, 4, 5 }, "Some additional context"));
    }

    [Fact]
    public void ShouldFailWhenListsDoNotMatch()
    {
        var subject = new[] { 1, 2, 6, 4, 5 };
        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(new[] { 1, 2, 3, 4, 5 }, "Some additional context"));
    }

    [Fact]
    public void ShouldPass()
    {
        var subject = new[] { 1, 2, 6, 4, 5 };
        subject.ShouldBeEquivalentTo(new[] { 1, 2, 6, 4, 5 });
    }

    [Fact]
    public void ShouldSayWhereAMultidimensionalArrayDiffers()
    {
        var subject = new int[2, 3, 4];
        subject[1, 0, 2] = 1;

        Should.Throw<ShouldAssertException>(() => subject.ShouldBeEquivalentTo(new int[2, 3, 4]))
            .Message.ShouldContain("Element [1,0,2] [System.Int32]");
    }

    // The text of a path takes several times the memory of comparing two items (#1563).
    [Fact]
    public void ShouldNotWritePathsOutForItemsThatAreEqual()
    {
        const int count = 10_000;
        var subject = Enumerable.Range(0, count).ToArray();
        var expected = Enumerable.Range(0, count).ToArray();
        subject.ShouldBeEquivalentTo(expected);

        var before = GC.GetAllocatedBytesForCurrentThread();
        subject.ShouldBeEquivalentTo(expected);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        (allocated / count).ShouldBeLessThan(250);
    }

    // Comparing equal arrays of nested structs should not allocate path nodes, copied lists, or boxed leaf members (#1563).
    [Fact]
    public void ShouldAvoidPerElementPathAndLeafBoxingAllocationsForNestedStructArrays()
    {
        const int count = 10_000;
        var subject = Enumerable.Range(0, count).Select(i => new OuterRecordStruct(i, new InnerRecordStruct(i * 2, $"item-{i}", i % 2 == 0))).ToArray();
        var expected = Enumerable.Range(0, count).Select(i => new OuterRecordStruct(i, new InnerRecordStruct(i * 2, $"item-{i}", i % 2 == 0))).ToArray();
        subject.ShouldBeEquivalentTo(expected);

        var before = GC.GetAllocatedBytesForCurrentThread();
        subject.ShouldBeEquivalentTo(expected);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        (allocated / count).ShouldBeLessThan(200);
    }

    [Fact]
    public void ShouldReportFullNestedPathWhenNestedStructArrayDiffers()
    {
        var subject = Enumerable.Range(0, 10).Select(i => new OuterRecordStruct(i, new InnerRecordStruct(i * 2, $"item-{i}", i % 2 == 0))).ToArray();
        var expected = Enumerable.Range(0, 10).Select(i => new OuterRecordStruct(i, new InnerRecordStruct(i * 2, $"item-{i}", i % 2 == 0))).ToArray();
        subject[5] = new OuterRecordStruct(5, new InnerRecordStruct(999, "different", true));

        var message = Should.Throw<ShouldAssertException>(() => subject.ShouldBeEquivalentTo(expected)).Message;

        message.ShouldContain("Element [5]");
        message.ShouldContain("Inner");
        message.ShouldContain("A [System.Int32]");
        message.ShouldContain("B [System.String]");
        message.ShouldContain("C [System.Boolean]");
    }

    [Fact]
    public void ShouldReadFastComparedLeafMemberOnlyOnceOnMismatchOrThrow()
    {
        // Warm up so the compiled typed comparer is active.
        new CountingLeaf(1).ShouldBeEquivalentTo(new CountingLeaf(1));
        new CountingLeaf(2).ShouldBeEquivalentTo(new CountingLeaf(2));

        var actual = new CountingLeaf(10);
        var expected = new CountingLeaf(20);
        Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(expected));
        actual.Reads.ShouldBe(1);
        expected.Reads.ShouldBe(1);

        var throwingActual = new CountingLeaf(10, throwOnRead: true);
        var throwingExpected = new CountingLeaf(10);
        Should.Throw<ShouldAssertException>(() => throwingActual.ShouldBeEquivalentTo(throwingExpected));
        throwingActual.Reads.ShouldBe(1);
        throwingExpected.Reads.ShouldBe(1);
    }

    [Fact]
    public void ShouldHandleUnorderedNestedStructArrays()
    {
        var subject = Enumerable.Range(0, 20).Select(i => new OuterRecordStruct(i, new InnerRecordStruct(i * 2, $"item-{i}", i % 2 == 0))).ToArray();
        var expected = subject.Reverse().ToArray();

        subject.ShouldBeEquivalentTo(expected, new EquivalencyOptions { IgnoreOrder = true });

        expected[0] = new OuterRecordStruct(999, new InnerRecordStruct(0, "missing", true));
        Should.Throw<ShouldAssertException>(() =>
            subject.ShouldBeEquivalentTo(expected, new EquivalencyOptions { IgnoreOrder = true }));
    }

    [Fact]
    public void ShouldDetectListMutationDuringEquivalencyComparison()
    {
        var actual = new List<int> { 1, 2 };
        var expected = new List<int> { 1, 9 };
        var calls = 0;
        var options = new EquivalencyOptions().UseEquality<int>((e, a) =>
        {
            if (++calls == 1)
            {
                actual.RemoveAt(1);
                expected.RemoveAt(1);
            }

            return e == a;
        });

        Should.Throw<InvalidOperationException>(() => actual.ShouldBeEquivalentTo(expected, options));
    }

    [Fact]
    public void ShouldKeepConsistentResultsForMutatingStructGetterOnColdAndWarmShapes()
    {
        // Both cold (reflection) and warm (compiled) accesses must read/mutate the same boxed struct instance.
        for (var i = 0; i < 4; i++)
        {
            new StatefulStruct().ShouldBeEquivalentTo(new StatefulStruct());
            new StatefulStruct().ShouldBeEquivalentTo(new { Next = (int?)1, Current = 1 });
        }
    }

    [Fact]
    public void ShouldPreserveTargetInvocationExceptionThrownByGetterOnColdAndWarmShapes()
    {
        for (var i = 0; i < 4; i++)
        {
            var ex = Should.Throw<ShouldAssertException>(() =>
                new ThrowingTargetInvocation().ShouldBeEquivalentTo(new ThrowingTargetInvocation()));
            var aggregate = ex.InnerException.ShouldBeOfType<AggregateException>();
            aggregate.InnerExceptions.Count.ShouldBe(2);
            aggregate.InnerExceptions[0].ShouldBeOfType<TargetInvocationException>();
            aggregate.InnerExceptions[1].ShouldBeOfType<TargetInvocationException>();
        }
    }

    private sealed class ThrowingTargetInvocation
    {
        public int? Value => throw new TargetInvocationException(new InvalidOperationException("inner"));
    }

    private struct StatefulStruct
    {
        private int _reads;

        public int? Next => ++_reads;

        public int Current => _reads;
    }

    private readonly record struct InnerRecordStruct(int A, string B, bool C);

    private readonly record struct OuterRecordStruct(int Id, InnerRecordStruct Inner);

    private sealed class CountingLeaf(int value, bool throwOnRead = false)
    {
        public int Reads { get; private set; }

        public int Value
        {
            get
            {
                Reads++;
                if (throwOnRead)
                    throw new InvalidOperationException("boom");
                return value;
            }
        }
    }
}
