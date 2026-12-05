using Shouldly;
using Xunit;

namespace LangVersionCompatTests;

/// <summary>
/// The span <c>ShouldContain</c> and <c>ShouldNotContain</c> overloads sit beside the <c>IEnumerable&lt;T&gt;</c> ones
/// and are marked <c>[OverloadResolutionPriority(-1)]</c>, so that from C# 14, where arrays and strings convert to
/// spans as extension-method receivers, those keep binding to the <c>IEnumerable&lt;T&gt;</c> overloads.
///
/// This project is pinned to <c>LangVersion 12</c> (see the .csproj), where the attribute is silently a no-op. Arrays
/// and strings don't convert to spans as receivers there, so the span overloads mustn't make their calls ambiguous
/// (compare issues #1278 and #1284). The <em>compilation</em> of this file is the primary regression test; the runtime
/// assertions confirm spans reach the span overloads and collections still get the right answers.
/// </summary>
public class SpanShouldContainTests
{
    [Fact]
    public void Collections_bind_without_ambiguity()
    {
        int[] array = [1, 2, 3];
        array.ShouldContain(2);
        array.ShouldNotContain(4, "message");
        array.ShouldContain(2, EqualityComparer<int>.Default);
        new List<int> { 1 }.ShouldContain(1);
        "abc".ShouldContain('b');
        "abc".ShouldNotContain('d');

        Should.Throw<ShouldAssertException>(() => array.ShouldContain(4));
    }

    [Fact]
    public void Spans_bind_to_the_span_overloads()
    {
        Span<int> span = [1, 2, 3];
        span.ShouldContain(2);
        span.ShouldNotContain(4, EqualityComparer<int>.Default);

        var text = "abc".AsSpan();
        text.ShouldContain('b', "message");
        text.ShouldNotContain('d');

        Should.Throw<ShouldAssertException>(() => "abc".AsSpan().ShouldContain('d'))
            .Message.ShouldContain("should contain");
    }
}
