using Shouldly;
using Xunit;

namespace LangVersionCompatTests;

/// <summary>
/// Regression guard for Workstream 4 overload additions under <c>LangVersion 12</c>
/// (where <c>[OverloadResolutionPriority]</c> is ignored).
/// </summary>
public class ShouldNotBeAndSymmetryCompatTests
{
    [Fact]
    public void Enumerable_ShouldNotBe_overloads_are_unambiguous()
    {
        var lazy = new[] { 1, 2, 3 }.Select(x => x);
        lazy.ShouldNotBe(new[] { 1, 2, 4 });
        lazy.ShouldNotBe(new[] { 1, 2, 4 }, "should differ");
        lazy.ShouldNotBe(new[] { 1, 2, 4 }, ignoreOrder: true);
        lazy.ShouldNotBe(new[] { 1, 2, 4 }, ignoreOrder: true, "should differ");
        lazy.ShouldNotBe(new[] { 1, 2, 4 }, EqualityComparer<int>.Default);
        lazy.ShouldNotBe(new[] { 1, 2, 4 }, EqualityComparer<int>.Default, ignoreOrder: true);
        lazy.ShouldNotBe(new[] { 1, 2, 4 }, EqualityComparer<int>.Default, ignoreOrder: true, "should differ");

        var set = new HashSet<int> { 1, 2 };
        set.ShouldNotBe([1, 3]);
        set.ShouldNotBe([1, 3], "set should differ");
    }

    [Fact]
    public void String_ShouldNotBe_overloads_are_unambiguous()
    {
        "hello".ShouldNotBe("world");
        "hello".ShouldNotBe("world", "custom");
        "hello".ShouldNotBe("world", StringCompareShould.IgnoreCase);
        "hello".ShouldNotBe("world", StringCompareShould.IgnoreCase, "custom");
        "hello".ShouldNotBe("world", StringComparer.OrdinalIgnoreCase);
        "hello".ShouldNotBe("world", StringComparer.OrdinalIgnoreCase, "custom");
    }

    [Fact]
    public void Numeric_ShouldNotBe_tolerance_overloads_are_unambiguous()
    {
        1.0.ShouldNotBe(2.0);
        1.0.ShouldNotBe(2.0, "custom");
        1.0.ShouldNotBe(2.0, 0.1);
        1.0.ShouldNotBe(2.0, 0.1, "custom");

        1.0f.ShouldNotBe(2.0f);
        1.0f.ShouldNotBe(2.0f, "custom");
        1.0f.ShouldNotBe(2.0f, 0.1);
        1.0f.ShouldNotBe(2.0f, 0.1, "custom");

        1.0m.ShouldNotBe(2.0m);
        1.0m.ShouldNotBe(2.0m, "custom");
        1.0m.ShouldNotBe(2.0m, 0.1m);
        1.0m.ShouldNotBe(2.0m, 0.1m, "custom");
    }

    [Fact]
    public void Memory_and_ReadOnlyMemory_overloads_are_unambiguous()
    {
        Memory<int> memory = new[] { 1, 2, 3 };
        ReadOnlyMemory<int> readOnly = new[] { 1, 2, 3 };
        ReadOnlyMemory<int> other = new[] { 1, 2, 4 };

        memory.ShouldBe(memory);
        memory.ShouldBe(readOnly);
        memory.ShouldBe(new[] { 1, 2, 3 });
        readOnly.ShouldBe(memory);
        readOnly.ShouldBe(readOnly);
        readOnly.ShouldBe(new[] { 1, 2, 3 });

        memory.ShouldNotBe(new[] { 1, 2, 4 }.AsMemory());
        memory.ShouldNotBe(other);
        memory.ShouldNotBe(new[] { 1, 2, 4 });
        readOnly.ShouldNotBe(new[] { 1, 2, 4 }.AsMemory());
        readOnly.ShouldNotBe(other);
        readOnly.ShouldNotBe(new[] { 1, 2, 4 });
    }

    [Fact]
    public void Sequence_tolerance_with_ignoreOrder_overloads_are_unambiguous()
    {
        new[] { 1.0, 2.0 }.ShouldBe(new[] { 1.05, 2.0 }, 0.1);
        new[] { 1.0, 2.0 }.ShouldBe(new[] { 1.05, 2.0 }, 0.1, "custom");
        new[] { 1.0, 2.0 }.ShouldBe(new[] { 2.0, 1.05 }, 0.1, ignoreOrder: true);
        new[] { 1.0, 2.0 }.ShouldBe(new[] { 2.0, 1.05 }, 0.1, ignoreOrder: true, "custom");

        new[] { 1.0f, 2.0f }.ShouldBe(new[] { 1.05f, 2.0f }, 0.1);
        new[] { 1.0f, 2.0f }.ShouldBe(new[] { 1.05f, 2.0f }, 0.1, "custom");
        new[] { 1.0f, 2.0f }.ShouldBe(new[] { 2.0f, 1.05f }, 0.1, ignoreOrder: true);
        new[] { 1.0f, 2.0f }.ShouldBe(new[] { 2.0f, 1.05f }, 0.1, ignoreOrder: true, "custom");

        new[] { 1.0m, 2.0m }.ShouldBe(new[] { 1.05m, 2.0m }, 0.1m);
        new[] { 1.0m, 2.0m }.ShouldBe(new[] { 1.05m, 2.0m }, 0.1m, "custom");
        new[] { 1.0m, 2.0m }.ShouldBe(new[] { 2.0m, 1.05m }, 0.1m, ignoreOrder: true);
        new[] { 1.0m, 2.0m }.ShouldBe(new[] { 2.0m, 1.05m }, 0.1m, ignoreOrder: true, "custom");
    }
}
