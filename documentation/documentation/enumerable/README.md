# Enumerable

## Spans

`Span<T>` and `ReadOnlySpan<T>` have their own overloads of `ShouldContain` and `ShouldNotContain` (by value, comparer, predicate or tolerance), `ShouldAllBe`, `ShouldBeEmpty`, `ShouldNotBeEmpty`, `ShouldHaveSingleItem`, `ShouldBeSubsetOf`, `ShouldBeUnique`, `ShouldBeInOrder`, `ShouldBeOfTypes`, and `ShouldBe` for strings with a `Case`. They compare elements the way the enumerable assertions do and fail with the same messages. An array or a string still uses the enumerable overloads.
