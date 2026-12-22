using Shouldly;
using Xunit;

namespace LangVersionCompatTests;

/// <summary>
/// The typed integer <c>ShouldBe</c> / <c>ShouldNotBe</c> overloads sit beside the generic
/// <c>ShouldBe&lt;T&gt;(T?, T?, ...)</c>. Compiling this file under <c>LangVersion 12</c> guards
/// that calls with a literal, a same-typed value, a wider receiver or a boxed value stay
/// unambiguous without <c>[OverloadResolutionPriority]</c>.
/// </summary>
public class ShouldBeIntegerLiteralTests
{
    [Fact]
    public void Literals_bind_on_small_integer_receivers()
    {
        byte b = 5;
        sbyte sb = -5;
        short s = 5;
        ushort us = 5;
        uint u = 5;
        ulong ul = 5;
        nuint nu = 5;
        byte? nb = 5;
        uint? none = null;

        b.ShouldBe(5);
        sb.ShouldBe(-5);
        s.ShouldBe(5);
        us.ShouldBe(5);
        u.ShouldBe(5);
        ul.ShouldBe(5);
        nu.ShouldBe(5);
        nb.ShouldBe(5);
        none.ShouldBe(null);

        b.ShouldNotBe(6);
        u.ShouldNotBe(6);
        nb.ShouldNotBe(6);
        none.ShouldNotBe(6);
    }

    [Fact]
    public void Existing_call_shapes_still_compile()
    {
        byte b = 5;
        byte same = 5;
        byte? nb = 5;
        short s = 5;
        object boxed = (byte)5;

        b.ShouldBe(same);
        b.ShouldBe(same, "custom message");
        b.ShouldBe(same, EqualityComparer<byte>.Default);
        nb.ShouldBe(b);
        s.ShouldBe(b);
        b.ShouldBe(boxed);
        boxed.ShouldBe(b);
        5.ShouldBe(b);
        5L.ShouldBe(5);
        ShouldBeTestExtensions.ShouldBe(b, 5);
        ShouldBeTestExtensions.ShouldNotBe(b, 6);
    }

    [Fact]
    public void Failure_names_the_actual_expression()
    {
        byte red = 254;

        var ex = Should.Throw<ShouldAssertException>(() => red.ShouldBe(255));

        ex.Message.ShouldStartWith("red");
        ex.Message.ShouldContain("255");
        ex.Message.ShouldContain("254");
    }
}
