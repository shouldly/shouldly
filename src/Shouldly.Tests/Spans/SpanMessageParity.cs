namespace Shouldly.Tests.Spans;

/// <summary>
/// The span counterparts of the enumerable assertions fail with the message the <c>IEnumerable&lt;T&gt;</c> overload gives
/// for an array of the same elements, for <see cref="ReadOnlySpan{T}"/> and <see cref="Span{T}"/> alike. Each case
/// passes the same lambda text three times: it binds to a different overload for each receiver type.
/// </summary>
public class SpanMessageParity
{
    delegate void OnArray<T>(T[] target);
    delegate void OnReadOnlySpan<T>(ReadOnlySpan<T> target);
    delegate void OnSpan<T>(Span<T> target);

    record ParityCase(string Assertion, Action OnArray, Action OnReadOnlySpan, Action OnSpan);

    static ParityCase For<T>(string assertion, T[] items, OnArray<T> onArray, OnReadOnlySpan<T> onReadOnlySpan, OnSpan<T> onSpan) =>
        new(assertion, () => onArray([.. items]), () => onReadOnlySpan([.. items]), () => onSpan([.. items]));

    static readonly int[] Numbers = [3, 1, 2, 2];
    static readonly string[] Strings = ["a", "B"];
    static readonly object[] Objects = [1, "a"];
    static readonly double[] Doubles = [1.0, 2.0];
    static readonly float[] Floats = [1f, 2f];
    static readonly string[] MixedCase = ["a", "A"];

    // "target" stands in for the expression that is captured, so that the three messages name the same one.
#pragma warning disable SHLDLY0006
    static readonly ParityCase[] Cases =
    [
        For("ShouldContain(value)", Numbers,
            _ => _.ShouldContain(5, "context", "target"),
            _ => _.ShouldContain(5, "context", "target"),
            _ => _.ShouldContain(5, "context", "target")),
        For("ShouldContain(value, comparer)", Strings,
            _ => _.ShouldContain("c", StringComparer.OrdinalIgnoreCase, "context", "target"),
            _ => _.ShouldContain("c", StringComparer.OrdinalIgnoreCase, "context", "target"),
            _ => _.ShouldContain("c", StringComparer.OrdinalIgnoreCase, "context", "target")),
        For("ShouldNotContain(value)", Numbers,
            _ => _.ShouldNotContain(2, "context", "target"),
            _ => _.ShouldNotContain(2, "context", "target"),
            _ => _.ShouldNotContain(2, "context", "target")),
        For("ShouldNotContain(value, comparer)", Strings,
            _ => _.ShouldNotContain("b", StringComparer.OrdinalIgnoreCase, "context", "target"),
            _ => _.ShouldNotContain("b", StringComparer.OrdinalIgnoreCase, "context", "target"),
            _ => _.ShouldNotContain("b", StringComparer.OrdinalIgnoreCase, "context", "target")),
        For("ShouldContain(predicate)", Numbers,
            _ => _.ShouldContain(number => number > 5, "context", "target"),
            _ => _.ShouldContain(number => number > 5, "context", "target"),
            _ => _.ShouldContain(number => number > 5, "context", "target")),
        For("ShouldContain(predicate, count)", Numbers,
            _ => _.ShouldContain(number => number == 2, 3, "context", "target"),
            _ => _.ShouldContain(number => number == 2, 3, "context", "target"),
            _ => _.ShouldContain(number => number == 2, 3, "context", "target")),
        For("ShouldNotContain(predicate)", Numbers,
            _ => _.ShouldNotContain(number => number < 3, "context", "target"),
            _ => _.ShouldNotContain(number => number < 3, "context", "target"),
            _ => _.ShouldNotContain(number => number < 3, "context", "target")),
        For("ShouldAllBe", Numbers,
            _ => _.ShouldAllBe(number => number > 1, "context", "target"),
            _ => _.ShouldAllBe(number => number > 1, "context", "target"),
            _ => _.ShouldAllBe(number => number > 1, "context", "target")),
        For("ShouldBeEmpty", Numbers,
            _ => _.ShouldBeEmpty("context", "target"),
            _ => _.ShouldBeEmpty("context", "target"),
            _ => _.ShouldBeEmpty("context", "target")),
        For("ShouldNotBeEmpty", Array.Empty<int>(),
            _ => _.ShouldNotBeEmpty("context", "target"),
            _ => _.ShouldNotBeEmpty("context", "target"),
            _ => _.ShouldNotBeEmpty("context", "target")),
        For("ShouldHaveSingleItem(many)", Numbers,
            _ => _.ShouldHaveSingleItem("context", "target"),
            _ => _.ShouldHaveSingleItem("context", "target"),
            _ => _.ShouldHaveSingleItem("context", "target")),
        For("ShouldHaveSingleItem(none)", Array.Empty<int>(),
            _ => _.ShouldHaveSingleItem("context", "target"),
            _ => _.ShouldHaveSingleItem("context", "target"),
            _ => _.ShouldHaveSingleItem("context", "target")),
        For("ShouldContain(double, tolerance)", Doubles,
            _ => _.ShouldContain(1.5, 0.1, "context", "target"),
            _ => _.ShouldContain(1.5, 0.1, "context", "target"),
            _ => _.ShouldContain(1.5, 0.1, "context", "target")),
        For("ShouldContain(float, tolerance)", Floats,
            _ => _.ShouldContain(1.5f, 0.1, "context", "target"),
            _ => _.ShouldContain(1.5f, 0.1, "context", "target"),
            _ => _.ShouldContain(1.5f, 0.1, "context", "target")),
        For("ShouldBeSubsetOf", Numbers,
            _ => _.ShouldBeSubsetOf([1, 2], "context", "target"),
            _ => _.ShouldBeSubsetOf([1, 2], "context", "target"),
            _ => _.ShouldBeSubsetOf([1, 2], "context", "target")),
        For("ShouldBeSubsetOf(comparer)", Strings,
            _ => _.ShouldBeSubsetOf(["A"], StringComparer.OrdinalIgnoreCase, "context", "target"),
            _ => _.ShouldBeSubsetOf(["A"], StringComparer.OrdinalIgnoreCase, "context", "target"),
            _ => _.ShouldBeSubsetOf(["A"], StringComparer.OrdinalIgnoreCase, "context", "target")),
        For("ShouldBeUnique", Numbers,
            _ => _.ShouldBeUnique("context", "target"),
            _ => _.ShouldBeUnique("context", "target"),
            _ => _.ShouldBeUnique("context", "target")),
        For("ShouldBeUnique(comparer)", MixedCase,
            _ => _.ShouldBeUnique(StringComparer.OrdinalIgnoreCase, "context", "target"),
            _ => _.ShouldBeUnique(StringComparer.OrdinalIgnoreCase, "context", "target"),
            _ => _.ShouldBeUnique(StringComparer.OrdinalIgnoreCase, "context", "target")),
        For("ShouldBe(strings, case)", Strings,
            _ => _.ShouldBe(["A", "b"], Case.Sensitive, "context", "target"),
            _ => _.ShouldBe(["A", "b"], Case.Sensitive, "context", "target"),
            _ => _.ShouldBe(["A", "b"], Case.Sensitive, "context", "target")),
        For("ShouldBeInOrder", Numbers,
            _ => _.ShouldBeInOrder("context", "target"),
            _ => _.ShouldBeInOrder("context", "target"),
            _ => _.ShouldBeInOrder("context", "target")),
        For("ShouldBeInOrder(direction)", Numbers,
            _ => _.ShouldBeInOrder(SortDirection.Descending, "context", "target"),
            _ => _.ShouldBeInOrder(SortDirection.Descending, "context", "target"),
            _ => _.ShouldBeInOrder(SortDirection.Descending, "context", "target")),
        For("ShouldBeInOrder(direction, comparer)", Numbers,
            _ => _.ShouldBeInOrder(SortDirection.Ascending, Comparer<int>.Create((left, right) => right.CompareTo(left)), "context", "target"),
            _ => _.ShouldBeInOrder(SortDirection.Ascending, Comparer<int>.Create((left, right) => right.CompareTo(left)), "context", "target"),
            _ => _.ShouldBeInOrder(SortDirection.Ascending, Comparer<int>.Create((left, right) => right.CompareTo(left)), "context", "target")),
        For("ShouldBeOfTypes", Objects,
            _ => _.ShouldBeOfTypes([typeof(int), typeof(int)], "context", "target"),
            _ => _.ShouldBeOfTypes([typeof(int), typeof(int)], "context", "target"),
            _ => _.ShouldBeOfTypes([typeof(int), typeof(int)], "context", "target")),
    ];
#pragma warning restore SHLDLY0006

    public static TheoryData<string> Assertions => [.. Cases.Select(_ => _.Assertion)];

    [Theory]
    [MemberData(nameof(Assertions))]
    public void Span_overloads_fail_as_the_enumerable_one_does(string assertion)
    {
        var testCase = Cases.Single(_ => _.Assertion == assertion);
        var onArray = Should.Throw<ShouldAssertException>(testCase.OnArray).Message;

        Should.Throw<ShouldAssertException>(testCase.OnReadOnlySpan).Message.ShouldBe(onArray);
        Should.Throw<ShouldAssertException>(testCase.OnSpan).Message.ShouldBe(onArray);
    }
}
