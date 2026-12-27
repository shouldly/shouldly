namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class ThrowingGetterScenario
{
    [Fact]
    public void ShouldFailCleanlyWhenBothSidesThrowSameException()
    {
        var subject = Result<int, string>.Success(42);
        var expected = Result<int, string>.Success(42);

        Verify.ShouldFail(() =>
            subject.ShouldBeEquivalentTo(expected, "Some additional context"));
    }

    [Fact]
    public void ShouldFailCleanlyWhenBothSidesThrowDifferentExceptions()
    {
        var subject = new ThrowingHolder("actual boom");
        var expected = new ThrowingHolder("expected boom");

        var ex = Should.Throw<ShouldAssertException>(() => subject.ShouldBeEquivalentTo(expected));
        ex.Message.ShouldContain("Reading member threw on expected");
        ex.Message.ShouldContain("System.InvalidOperationException: expected boom");
        ex.Message.ShouldContain("and on actual");
        ex.Message.ShouldContain("System.InvalidOperationException: actual boom");

        var aggregate = ex.InnerException.ShouldBeOfType<AggregateException>();
        aggregate.InnerExceptions.Count.ShouldBe(2);
        aggregate.InnerExceptions.Select(e => e.Message).ShouldBe(["actual boom", "expected boom"]);
        aggregate.InnerExceptions.ShouldAllBe(e => !string.IsNullOrEmpty(e.StackTrace));
    }

    [Fact]
    public void ShouldFailCleanlyWhenOnlyActualThrows()
    {
        var subject = Result<int, string>.Failure("bad");
        var expected = Result<int, string>.Success(42);

        var ex = Should.Throw<ShouldAssertException>(() => subject.ShouldBeEquivalentTo(expected));
        ex.Message.ShouldContain("Value");
        ex.Message.ShouldContain("Expected value to be");
        ex.Message.ShouldContain("42");
        ex.Message.ShouldContain("but reading member threw");
        ex.Message.ShouldContain("System.InvalidOperationException: No value");
    }

    [Fact]
    public void ShouldPreserveSingleThrownExceptionAsInnerException()
    {
        var returned = new ExceptionHolder(new InvalidOperationException("returned"), throwOnRead: false);
        var throws = new ExceptionHolder(null, throwOnRead: true);

        var ex = Should.Throw<ShouldAssertException>(() => throws.ShouldBeEquivalentTo(returned));
        var inner = ex.InnerException.ShouldBeOfType<InvalidOperationException>();
        inner.Message.ShouldBe("getter threw");
        inner.StackTrace.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ShouldFailCleanlyWhenOnlyExpectedThrows()
    {
        var subject = Result<int, string>.Success(42);
        var expected = Result<int, string>.Failure("bad");

        var ex = Should.Throw<ShouldAssertException>(() => subject.ShouldBeEquivalentTo(expected));
        ex.Message.ShouldContain("Value");
        ex.Message.ShouldContain("Reading member on expected threw");
        ex.Message.ShouldContain("System.InvalidOperationException: No value");
        ex.Message.ShouldContain("while actual was");
        ex.Message.ShouldContain("42");
    }

    [Fact]
    public void ShouldDistinguishReturnedExceptionValueFromThrownException()
    {
        var returned = new ExceptionHolder(new InvalidOperationException("returned"), throwOnRead: false);
        var throws = new ExceptionHolder(null, throwOnRead: true);

        var actualThrows = Should.Throw<ShouldAssertException>(() => throws.ShouldBeEquivalentTo(returned));
        actualThrows.Message.ShouldContain("but reading member threw");
        actualThrows.Message.ShouldContain("System.InvalidOperationException: getter threw");

        var expectedThrows = Should.Throw<ShouldAssertException>(() => returned.ShouldBeEquivalentTo(throws));
        expectedThrows.Message.ShouldContain("Reading member on expected threw");
        expectedThrows.Message.ShouldContain("System.InvalidOperationException: getter threw");
    }

    [Fact]
    public void ShouldNotFoldThrowingMemberInsideTypeWithOwnEqualsAndToString()
    {
        var subject = Result<int, string>.Failure("bad");
        var expected = Result<int, string>.Success(42);

        var ex = Should.Throw<ShouldAssertException>(() => subject.ShouldBeEquivalentTo(expected));
        ex.Message.ShouldContain("but reading member threw");
        ex.Message.ShouldContain("Reading member on expected threw");
        ex.Message.ShouldNotContain("they differ at");
    }

    [Fact]
    public void ShouldFailCleanlyInsideUnorderedCollection()
    {
        var subject = new[] { Result<int, string>.Success(1) };
        var expected = new[] { Result<int, string>.Success(1) };

        Should.Throw<ShouldAssertException>(() =>
            subject.ShouldBeEquivalentTo(expected, new EquivalencyOptions { IgnoreOrder = true }));
    }

    [Fact]
    public void ShouldPassWhenThrowingMemberIsIgnoredOrExcludedBySubset()
    {
        var subject = Result<int, string>.Success(42);
        var expected = Result<int, string>.Success(42);

        subject.ShouldBeEquivalentTo(expected, new EquivalencyOptions { MembersToIgnore = { nameof(Result<int, string>.Error) } });
        subject.ShouldBeEquivalentTo(new { IsSuccess = true, Value = 42 });
    }

    public readonly struct Result<T, E> : IEquatable<Result<T, E>>
    {
        private readonly T? _value;
        private readonly E? _error;

        private Result(bool isSuccess, T? value, E? error)
        {
            IsSuccess = isSuccess;
            _value = value;
            _error = error;
        }

        public static Result<T, E> Success(T value) => new(true, value, default);
        public static Result<T, E> Failure(E error) => new(false, default, error);

        public bool IsSuccess { get; }
        public T Value => IsSuccess ? _value! : throw new InvalidOperationException("No value");
        public E Error => !IsSuccess ? _error! : throw new InvalidOperationException("No error");

        public bool Equals(Result<T, E> other) =>
            IsSuccess == other.IsSuccess &&
            (IsSuccess
                ? System.Collections.Generic.EqualityComparer<T>.Default.Equals(_value!, other._value!)
                : System.Collections.Generic.EqualityComparer<E>.Default.Equals(_error!, other._error!));

        public override bool Equals(object? obj) => obj is Result<T, E> other && Equals(other);

        public override int GetHashCode() =>
            IsSuccess ? (_value?.GetHashCode() ?? 0) : (_error?.GetHashCode() ?? 0);

        public override string ToString() => IsSuccess ? $"Success({_value})" : $"Failure({_error})";
    }

    private sealed class ThrowingHolder(string message)
    {
        public string Boom => throw new InvalidOperationException(message);
    }

    private sealed class ExceptionHolder(Exception? value, bool throwOnRead)
    {
        public Exception? Cause => throwOnRead ? throw new InvalidOperationException("getter threw") : value;
    }
}
