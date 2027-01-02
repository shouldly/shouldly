using JetBrains.Annotations;
using Shouldly.Internals;
using Shouldly.Internals.Failures;

namespace Shouldly;

public static partial class ShouldBeEnumerableTestExtensions
{
    // The span counterparts of the enumerable assertions, for Span<T> and ReadOnlySpan<T>.
    //
    // These overloads are marked as the lowest overload-resolution priority on
    // purpose, as the span ShouldBe overloads are. From C# 14, arrays and strings
    // gain an implicit span conversion for extension-method receivers, which C#
    // prefers over their conversion to IEnumerable<T>, so `someArray.ShouldContain(x)`
    // would otherwise bind here rather than to the IEnumerable<T> overload. That would
    // also change results: a null array or string converts to an empty span, so
    // `nullArray.ShouldBeEmpty()` would pass where it fails today. Demoting the span
    // overloads means a genuine span (which isn't an IEnumerable<T>) still selects
    // them, while arrays/strings keep their existing overloads and behaviour.
    //
    // The compiler only weighs priorities between overloads declared in the same
    // type, so these must stay in this class, alongside the IEnumerable<T> ones.
    //
    // A span is a ref struct: it can't be boxed, captured in a lambda or held by a
    // failure message. So the checks walk it in place and only copy it (ToArray) on
    // the failure path, where the message is allocating anyway. The checks that build
    // lists or sets of the elements regardless (ShouldBeSubsetOf, ShouldBeUnique,
    // ShouldBeOfTypes) copy it up front and hand it to the IEnumerable<T> overload,
    // so they behave and fail exactly as an array of the same elements does.

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains the expected value, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this ReadOnlySpan<T> actual, T expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!Membership.Contains(actual, expected))
            throw Fail.ShouldContain.With(expected, nearMiss: CaseNearMiss.In(actual, expected)).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains the expected value, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this Span<T> actual, T expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!Membership.Contains(actual, expected))
            throw Fail.ShouldContain.With(expected, nearMiss: CaseNearMiss.In(actual, expected)).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains the expected value using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this ReadOnlySpan<T> actual, T expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!Membership.Contains(actual, expected, comparer))
            throw Fail.ShouldContain.With(expected, nearMiss: CaseNearMiss.In(actual, expected)).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains the expected value using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this Span<T> actual, T expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!Membership.Contains(actual, expected, comparer))
            throw Fail.ShouldContain.With(expected, nearMiss: CaseNearMiss.In(actual, expected)).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> does not contain the expected value, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this ReadOnlySpan<T> actual, T expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (Membership.Contains(actual, expected))
            throw Fail.ShouldNotContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> does not contain the expected value, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this Span<T> actual, T expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (Membership.Contains(actual, expected))
            throw Fail.ShouldNotContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> does not contain the expected value using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this ReadOnlySpan<T> actual, T expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (Membership.Contains(actual, expected, comparer))
            throw Fail.ShouldNotContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> does not contain the expected value using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this Span<T> actual, T expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (Membership.Contains(actual, expected, comparer))
            throw Fail.ShouldNotContain.With(expected).For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains the expected number of elements matching the predicate.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this ReadOnlySpan<T> actual, [InstantHandle] Expression<Func<T, bool>> elementPredicate, int expectedCount, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null,
        [CallerArgumentExpression(nameof(elementPredicate))] string? predicateExpression = null) =>
        AssertSpanMatchCount(actual, elementPredicate, expectedCount, customMessage, actualExpression, predicateExpression);

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains the expected number of elements matching the predicate.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this Span<T> actual, [InstantHandle] Expression<Func<T, bool>> elementPredicate, int expectedCount, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null,
        [CallerArgumentExpression(nameof(elementPredicate))] string? predicateExpression = null) =>
        AssertSpanMatchCount(actual, elementPredicate, expectedCount, customMessage, actualExpression, predicateExpression);

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains at least one element matching the predicate.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this ReadOnlySpan<T> actual, [InstantHandle] Expression<Func<T, bool>> elementPredicate, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null,
        [CallerArgumentExpression(nameof(elementPredicate))] string? predicateExpression = null) =>
        AssertSpanContainsMatch(actual, elementPredicate, customMessage, actualExpression, predicateExpression);

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains at least one element matching the predicate.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain<T>(this Span<T> actual, [InstantHandle] Expression<Func<T, bool>> elementPredicate, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null,
        [CallerArgumentExpression(nameof(elementPredicate))] string? predicateExpression = null) =>
        AssertSpanContainsMatch(actual, elementPredicate, customMessage, actualExpression, predicateExpression);

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> does not contain any elements matching the predicate.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this ReadOnlySpan<T> actual, [InstantHandle] Expression<Func<T, bool>> elementPredicate, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null,
        [CallerArgumentExpression(nameof(elementPredicate))] string? predicateExpression = null) =>
        AssertSpanContainsNoMatch(actual, elementPredicate, customMessage, actualExpression, predicateExpression);

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> does not contain any elements matching the predicate.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotContain<T>(this Span<T> actual, [InstantHandle] Expression<Func<T, bool>> elementPredicate, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null,
        [CallerArgumentExpression(nameof(elementPredicate))] string? predicateExpression = null) =>
        AssertSpanContainsNoMatch(actual, elementPredicate, customMessage, actualExpression, predicateExpression);

    /// <summary>
    /// Asserts that all elements in the <see cref="ReadOnlySpan{T}"/> satisfy the predicate.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldAllBe<T>(this ReadOnlySpan<T> actual, [InstantHandle] Expression<Func<T, bool>> elementPredicate, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null,
        [CallerArgumentExpression(nameof(elementPredicate))] string? predicateExpression = null) =>
        AssertSpanAllMatch(actual, elementPredicate, customMessage, actualExpression, predicateExpression);

    /// <summary>
    /// Asserts that all elements in the <see cref="Span{T}"/> satisfy the predicate.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldAllBe<T>(this Span<T> actual, [InstantHandle] Expression<Func<T, bool>> elementPredicate, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null,
        [CallerArgumentExpression(nameof(elementPredicate))] string? predicateExpression = null) =>
        AssertSpanAllMatch(actual, elementPredicate, customMessage, actualExpression, predicateExpression);

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> is empty.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeEmpty<T>(this ReadOnlySpan<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!actual.IsEmpty)
            throw Fail.ShouldBeEmpty.For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> is empty.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeEmpty<T>(this Span<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (!actual.IsEmpty)
            throw Fail.ShouldBeEmpty.For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> is not empty.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotBeEmpty<T>(this ReadOnlySpan<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (actual.IsEmpty)
            throw Fail.ShouldNotBeEmpty.For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> is not empty.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldNotBeEmpty<T>(this Span<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (actual.IsEmpty)
            throw Fail.ShouldNotBeEmpty.For(actual.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains exactly one element and returns it.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static T ShouldHaveSingleItem<T>(this ReadOnlySpan<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (actual.Length != 1)
            throw Fail.ShouldHaveSingleItem.For(actual.ToArray(), customMessage, actualExpression);

        return actual[0];
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains exactly one element and returns it.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static T ShouldHaveSingleItem<T>(this Span<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        if (actual.Length != 1)
            throw Fail.ShouldHaveSingleItem.For(actual.ToArray(), customMessage, actualExpression);

        return actual[0];
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains a float value within the specified tolerance.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain(this ReadOnlySpan<float> actual, float expected, double tolerance, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanContainsWithin(actual, expected, tolerance, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains a float value within the specified tolerance.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain(this Span<float> actual, float expected, double tolerance, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanContainsWithin(actual, expected, tolerance, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains a double value within the specified tolerance.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain(this ReadOnlySpan<double> actual, double expected, double tolerance, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanContainsWithin(actual, expected, tolerance, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains a double value within the specified tolerance.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldContain(this Span<double> actual, double expected, double tolerance, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanContainsWithin(actual, expected, tolerance, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> is a subset of the expected span, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeSubsetOf<T>(this ReadOnlySpan<T> actual, ReadOnlySpan<T> expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeSubsetOf(expected.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> is a subset of the expected span, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeSubsetOf<T>(this Span<T> actual, ReadOnlySpan<T> expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeSubsetOf(expected.ToArray(), customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> is a subset of the expected span using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeSubsetOf<T>(this ReadOnlySpan<T> actual, ReadOnlySpan<T> expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeSubsetOf(expected.ToArray(), comparer, customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> is a subset of the expected span using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeSubsetOf<T>(this Span<T> actual, ReadOnlySpan<T> expected, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeSubsetOf(expected.ToArray(), comparer, customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains only unique elements, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeUnique<T>(this ReadOnlySpan<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeUnique(customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains only unique elements, comparing elements as <c>ShouldBe</c> does.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeUnique<T>(this Span<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeUnique(customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> contains only unique elements using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeUnique<T>(this ReadOnlySpan<T> actual, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeUnique(comparer, customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> contains only unique elements using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeUnique<T>(this Span<T> actual, IEqualityComparer<T> comparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeUnique(comparer, customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> of strings equals the expected span with the specified case sensitivity.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBe(this ReadOnlySpan<string> actual, ReadOnlySpan<string> expected, Case caseSensitivity, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanEqualForCase(actual, expected, caseSensitivity, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> of strings equals the expected span with the specified case sensitivity.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBe(this Span<string> actual, ReadOnlySpan<string> expected, Case caseSensitivity, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanEqualForCase(actual, expected, caseSensitivity, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> is in ascending order.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeInOrder<T>(this ReadOnlySpan<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanInOrder(actual, SortDirection.Ascending, null, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> is in ascending order.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeInOrder<T>(this Span<T> actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanInOrder(actual, SortDirection.Ascending, null, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> is in the specified order.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeInOrder<T>(this ReadOnlySpan<T> actual, SortDirection expectedSortDirection, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanInOrder(actual, expectedSortDirection, null, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> is in the specified order.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeInOrder<T>(this Span<T> actual, SortDirection expectedSortDirection, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanInOrder(actual, expectedSortDirection, null, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="ReadOnlySpan{T}"/> is in the specified order using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeInOrder<T>(this ReadOnlySpan<T> actual, SortDirection expectedSortDirection, IComparer<T>? customComparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanInOrder(actual, expectedSortDirection, customComparer, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the <see cref="Span{T}"/> is in the specified order using the specified comparer.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeInOrder<T>(this Span<T> actual, SortDirection expectedSortDirection, IComparer<T>? customComparer, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null) =>
        AssertSpanInOrder(actual, expectedSortDirection, customComparer, customMessage, actualExpression);

    /// <summary>
    /// Asserts that the elements in the <see cref="ReadOnlySpan{T}"/> are of the specified types.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeOfTypes<T>(this ReadOnlySpan<T> actual, Type[] expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeOfTypes(expected, customMessage, actualExpression);
    }

    /// <summary>
    /// Asserts that the elements in the <see cref="Span{T}"/> are of the specified types.
    /// </summary>
    [OverloadResolutionPriority(-1)]
    public static void ShouldBeOfTypes<T>(this Span<T> actual, Type[] expected, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
    {
        IEnumerable<T> actualItems = actual.ToArray();
        actualItems.ShouldBeOfTypes(expected, customMessage, actualExpression);
    }

    private static void AssertSpanMatchCount<T>(ReadOnlySpan<T> actual, Expression<Func<T, bool>> elementPredicate, int expectedCount, string? customMessage, string? actualExpression, string? predicateExpression)
    {
        var condition = elementPredicate.Compile();
        var actualCount = 0;
        foreach (var item in actual)
        {
            if (condition(item))
                actualCount++;
        }

        if (actualCount != expectedCount)
            throw Fail.ShouldContain.WithCondition(elementPredicate.Body, predicateExpression, expectedCount).For(actual.ToArray(), customMessage, actualExpression);
    }

    private static void AssertSpanContainsMatch<T>(ReadOnlySpan<T> actual, Expression<Func<T, bool>> elementPredicate, string? customMessage, string? actualExpression, string? predicateExpression)
    {
        var condition = elementPredicate.Compile();
        foreach (var item in actual)
        {
            if (condition(item))
                return;
        }

        throw Fail.ShouldContain.WithCondition(elementPredicate.Body, predicateExpression).For(actual.ToArray(), customMessage, actualExpression);
    }

    private static void AssertSpanContainsNoMatch<T>(ReadOnlySpan<T> actual, Expression<Func<T, bool>> elementPredicate, string? customMessage, string? actualExpression, string? predicateExpression)
    {
        var condition = elementPredicate.Compile();
        if (ElementsWhere(actual, condition, matches: true) is { } matchingElements)
            throw Fail.ShouldNotContain.WithConditionMatched(elementPredicate.Body, predicateExpression, matchingElements).For(actual.ToArray(), customMessage, actualExpression);
    }

    private static void AssertSpanAllMatch<T>(ReadOnlySpan<T> actual, Expression<Func<T, bool>> elementPredicate, string? customMessage, string? actualExpression, string? predicateExpression)
    {
        var condition = elementPredicate.Compile();
        if (ElementsWhere(actual, condition, matches: false) is { } failingElements)
            throw Fail.ShouldAllBe.With(elementPredicate.Body, predicateExpression, failingElements).For(actual.ToArray(), customMessage, actualExpression);
    }

    // The elements whose condition is <paramref name="matches"/>, in order; null when there are none, so a passing
    // check allocates nothing.
    private static List<T>? ElementsWhere<T>(ReadOnlySpan<T> actual, Func<T, bool> condition, bool matches)
    {
        List<T>? found = null;
        foreach (var item in actual)
        {
            if (condition(item) == matches)
                (found ??= []).Add(item);
        }

        return found;
    }

    private static void AssertSpanContainsWithin<T>(ReadOnlySpan<T> actual, T expected, double tolerance, string? customMessage, string? actualExpression)
    {
        var equality = Equality.WithinTolerance<T>(tolerance);
        foreach (var item in actual)
        {
            if (equality.Equal(item, expected))
                return;
        }

        throw Fail.ShouldContain.Within(expected, tolerance).For(actual.ToArray(), customMessage, actualExpression);
    }

    private static void AssertSpanEqualForCase(ReadOnlySpan<string> actual, ReadOnlySpan<string> expected, Case caseSensitivity, string? customMessage, string? actualExpression)
    {
        var elements = Equality.ForCase(caseSensitivity);
        if (!elements.MatchInOrder(actual, expected))
            throw Fail.ShouldBe.With(expected.ToArray(), Equality.OfSequences(elements)).For(actual.ToArray(), customMessage, actualExpression);
    }

    private static void AssertSpanInOrder<T>(ReadOnlySpan<T> actual, SortDirection expectedSortDirection, IComparer<T>? customComparer, string? customMessage, string? actualExpression)
    {
        var comparer = customComparer ?? Comparer<T>.Default;
        for (var i = 1; i < actual.Length; i++)
        {
            var comparison = comparer.Compare(actual[i - 1], actual[i]);

            // If 'ascending', the previous value should never be greater than the current value; if 'descending',
            // never less.
            var outOfOrder = expectedSortDirection == SortDirection.Ascending ? comparison > 0 : comparison < 0;
            if (outOfOrder)
                throw Fail.ShouldBeInOrder.With(expectedSortDirection, i, actual[i]).For(actual.ToArray(), customMessage, actualExpression);
        }
    }
}
