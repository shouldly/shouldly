#if NET8_0_OR_GREATER
using System.Buffers;
#endif
using System.Text.RegularExpressions;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class RefStructMemberScenario
{
    [Fact]
    public void ShouldSkipRefStructPropertiesAndCompareRemainingMembers()
    {
        var actual = new TextWithSpanView("hello", 42);
        var expected = new TextWithSpanView("hello", 42);

        actual.ShouldBeEquivalentTo(expected);

        var ex = Should.Throw<ShouldAssertException>(() =>
            actual.ShouldBeEquivalentTo(new TextWithSpanView("world", 42)));
        ex.Message.ShouldContain("Text");
    }

#if NET8_0_OR_GREATER
    // .NET Framework's RuntimeMethodInfo.Invoke throws NotSupportedException for ByRef return values;
    // .NET Core 2.1+ / .NET 8+ supports invoking ref-returning getters via reflection.
    [Fact]
    public void ShouldStillCompareRegularRefReturningProperties()
    {
        var actual = new WithRefInt(10);
        actual.ShouldBeEquivalentTo(new WithRefInt(10));

        var ex = Should.Throw<ShouldAssertException>(() =>
            actual.ShouldBeEquivalentTo(new WithRefInt(20)));
        ex.Message.ShouldContain("Value");
    }
#endif

    [Fact]
    public void ShouldFailVacuousGuardWhenOnlyPublicMembersAreRefStructs()
    {
        var ex = Should.Throw<ShouldAssertException>(() =>
            new SpanOnlyView([1, 2]).ShouldBeEquivalentTo(new SpanOnlyView([1, 2])));
        ex.Message.ShouldContain("Found no public members to compare on");
    }

    [Fact]
    public void ShouldFallbackToOwnEqualsWhenOnlyPublicMembersAreRefStructsAndTypeDefinesEquality()
    {
        new EquatableSpanOnlyView([1, 2]).ShouldBeEquivalentTo(new EquatableSpanOnlyView([1, 2]));
        Should.Throw<ShouldAssertException>(() =>
            new EquatableSpanOnlyView([1, 2]).ShouldBeEquivalentTo(new EquatableSpanOnlyView([1, 3])));
    }

    [Fact]
    public void ShouldCompareRegexGroupWithoutThrowingOnValueSpan()
    {
        var actual = Regex.Match("abc 123", @"(\d+)").Groups[1];
        var expected = Regex.Match("abc 123", @"(\d+)").Groups[1];

        actual.ShouldBeEquivalentTo(expected);

        Should.Throw<ShouldAssertException>(() =>
            Regex.Match("abc 123", @"(\d+)").Groups[1].ShouldBeEquivalentTo(Regex.Match("abc 456", @"(\d+)").Groups[1]));
    }

#if NET8_0_OR_GREATER
    [Fact]
    public void ShouldCompareArrayBufferWriterWithoutThrowingOnWrittenSpan()
    {
        var actual = new ArrayBufferWriter<byte>();
        actual.Write<byte>([1, 2, 3]);
        var expected = new ArrayBufferWriter<byte>();
        expected.Write<byte>([1, 2, 3]);

        actual.ShouldBeEquivalentTo(expected);
    }
#endif

    private sealed class TextWithSpanView(string text, int count)
    {
        public string Text { get; } = text;
        public int Count { get; } = count;
        public ReadOnlySpan<char> AsSpan => Text.AsSpan();
        public CustomRefStruct View => new(Count);
    }

    private readonly ref struct CustomRefStruct(int value)
    {
        public int Value { get; } = value;
    }

#if NET8_0_OR_GREATER
    private sealed class WithRefInt(int value)
    {
        private int _value = value;
        public ref int Value => ref _value;
    }
#endif

    private sealed class SpanOnlyView(byte[] data)
    {
        private readonly byte[] _data = data;
        public ReadOnlySpan<byte> Data => _data;
    }

    private sealed class EquatableSpanOnlyView(byte[] data) : IEquatable<EquatableSpanOnlyView>
    {
        private readonly byte[] _data = data;
        public ReadOnlySpan<byte> Data => _data;

        public bool Equals(EquatableSpanOnlyView? other) =>
            other is not null && _data.AsSpan().SequenceEqual(other._data);

        public override bool Equals(object? obj) => Equals(obj as EquatableSpanOnlyView);

        public override int GetHashCode() => _data.Length;
    }
}
