using Shouldly;
using Xunit;

namespace LangVersionCompatTests;

/// <summary>
/// The span counterparts of the enumerable assertions sit beside the <c>IEnumerable&lt;T&gt;</c> ones and are marked
/// <c>[OverloadResolutionPriority(-1)]</c>, so that from C# 14, where arrays and strings convert to spans as
/// extension-method receivers, those keep binding to the <c>IEnumerable&lt;T&gt;</c> overloads.
///
/// This project is pinned to <c>LangVersion 12</c> (see the .csproj), where the attribute is silently a no-op. Arrays
/// and strings don't convert to spans as receivers there, so the span overloads mustn't make their calls ambiguous
/// (compare issues #1278 and #1284). The <em>compilation</em> of this file is the primary regression test; the runtime
/// assertions confirm spans reach the span overloads and collections still get the right answers.
/// </summary>
public class SpanAssertionTests
{
    [Fact]
    public void Collections_bind_without_ambiguity()
    {
        int[] array = [1, 2, 3];
        array.ShouldContain(2);
        array.ShouldNotContain(4, "message");
        array.ShouldContain(2, EqualityComparer<int>.Default);
        array.ShouldContain(_ => _ > 2);
        array.ShouldContain(_ => _ > 1, 2);
        array.ShouldNotContain(_ => _ > 3);
        array.ShouldAllBe(_ => _ > 0);
        array.ShouldNotBeEmpty();
        array.ShouldBeSubsetOf([1, 2, 3, 4]);
        array.ShouldBeUnique();
        array.ShouldBeInOrder();
        array.ShouldBeOfTypes([typeof(int), typeof(int), typeof(int)]);
        new[] { 1.0 }.ShouldContain(1.05, 0.1);
        new[] { "a" }.ShouldBe(["A"], Case.Insensitive);
        new List<int> { 1 }.ShouldHaveSingleItem().ShouldBe(1);
        "abc".ShouldContain('b');
        "abc".ShouldNotContain('d');
        "abc".ShouldBeInOrder();
        "".ShouldBeEmpty();

        Should.Throw<ShouldAssertException>(() => array.ShouldContain(4));
    }

    [Fact]
    public void Spans_bind_to_the_span_overloads()
    {
        Span<int> span = [1, 2, 3];
        span.ShouldContain(2);
        span.ShouldNotContain(4, EqualityComparer<int>.Default);
        span.ShouldContain(_ => _ > 2);
        span.ShouldContain(_ => _ > 1, 2);
        span.ShouldNotContain(_ => _ > 3);
        span.ShouldAllBe(_ => _ > 0);
        span.ShouldNotBeEmpty();
        span.ShouldBeSubsetOf([1, 2, 3, 4]);
        span.ShouldBeUnique();
        span.ShouldBeInOrder();
        span.ShouldBeOfTypes([typeof(int), typeof(int), typeof(int)]);

        var text = "abc".AsSpan();
        text.ShouldContain('b', "message");
        text.ShouldNotContain('d');
        text.ShouldBeInOrder(SortDirection.Ascending);
        text.Slice(1, 1).ShouldHaveSingleItem().ShouldBe('b');
        text.Slice(3).ShouldBeEmpty();

        ReadOnlySpan<double> doubles = [1.0];
        doubles.ShouldContain(1.05, 0.1);

        ReadOnlySpan<string> strings = ["a"];
        strings.ShouldBe(["A"], Case.Insensitive);

        Should.Throw<ShouldAssertException>(() => "abc".AsSpan().ShouldContain('d'))
            .Message.ShouldContain("should contain");
    }
}
