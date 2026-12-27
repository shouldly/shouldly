namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class UseOwnEqualityScenario
{
    [Fact]
    public void ShouldCompareClosedTypeByOwnEquality()
    {
        var options = new EquivalencyOptions().UseOwnEquality<CaseInsensitivePath>();

        new CaseInsensitivePath("/api/users").ShouldBeEquivalentTo(new CaseInsensitivePath("/API/USERS"), options);
        new { Path = new CaseInsensitivePath("/api/users") }
            .ShouldBeEquivalentTo(new { Path = new CaseInsensitivePath("/API/USERS") }, options);

        var ex = Should.Throw<ShouldAssertException>(() =>
            new CaseInsensitivePath("/api/users").ShouldBeEquivalentTo(new CaseInsensitivePath("/api/orders"), options));
        ex.Message.ShouldContain("the equality rule for CaseInsensitivePath says they are not equal");
    }

    [Fact]
    public void ShouldHonourIEquatableWithoutEqualsObjectOverride()
    {
        var options = new EquivalencyOptions().UseOwnEquality<EquatableOnly>();

        new EquatableOnly(1, "actual").ShouldBeEquivalentTo(new EquatableOnly(1, "expected"), options);
        Should.Throw<ShouldAssertException>(() =>
            new EquatableOnly(1, "same").ShouldBeEquivalentTo(new EquatableOnly(2, "same"), options));
    }

    [Fact]
    public void ShouldCompareOpenGenericTypeDefinitionByOwnEquality()
    {
        var options = new EquivalencyOptions().UseOwnEquality(typeof(ThrowingGetterScenario.Result<,>));

        // Both closed instantiations are covered without touching throwing inactive getters.
        ThrowingGetterScenario.Result<int, string>.Success(42)
            .ShouldBeEquivalentTo(ThrowingGetterScenario.Result<int, string>.Success(42), options);
        ThrowingGetterScenario.Result<string, int>.Failure(404)
            .ShouldBeEquivalentTo(ThrowingGetterScenario.Result<string, int>.Failure(404), options);

        // Works inside graphs and collections.
        new { Outcome = ThrowingGetterScenario.Result<int, string>.Success(7) }
            .ShouldBeEquivalentTo(new { Outcome = ThrowingGetterScenario.Result<int, string>.Success(7) }, options);

        var ex = Should.Throw<ShouldAssertException>(() =>
            ThrowingGetterScenario.Result<int, string>.Success(1)
                .ShouldBeEquivalentTo(ThrowingGetterScenario.Result<int, string>.Success(2), options));
        ex.Message.ShouldContain("the equality rule for Result<T, E> says they are not equal");

        // Different active cases fail cleanly without throwing.
        Should.Throw<ShouldAssertException>(() =>
            ThrowingGetterScenario.Result<int, string>.Success(1)
                .ShouldBeEquivalentTo(ThrowingGetterScenario.Result<int, string>.Failure("err"), options));

        // Anonymous-type subset comparison still works because only one side matches the open generic.
        ThrowingGetterScenario.Result<int, string>.Success(42)
            .ShouldBeEquivalentTo(new { IsSuccess = true, Value = 42 }, options);
    }

    [Fact]
    public void ShouldCompareSubtypesOfOpenGenericClassAndInterfaceByOwnEquality()
    {
        var classOptions = new EquivalencyOptions().UseOwnEquality(typeof(OpenBase<>));
        new DerivedFromOpenBase(1, "a").ShouldBeEquivalentTo(new DerivedFromOpenBase(1, "b"), classOptions);
        Should.Throw<ShouldAssertException>(() =>
            new DerivedFromOpenBase(1, "a").ShouldBeEquivalentTo(new DerivedFromOpenBase(2, "a"), classOptions));

        var interfaceOptions = new EquivalencyOptions().UseOwnEquality(typeof(IOpenTagged<>));
        new TaggedValue<int>(1, "a").ShouldBeEquivalentTo(new TaggedValue<int>(1, "b"), interfaceOptions);
        Should.Throw<ShouldAssertException>(() =>
            new TaggedValue<int>(1, "a").ShouldBeEquivalentTo(new TaggedValue<int>(2, "a"), interfaceOptions));
    }

    [Fact]
    public void ShouldCompareTypesMatchingPredicateByOwnEquality()
    {
        var options = new EquivalencyOptions()
            .UseOwnEquality(t => t.IsDefined(typeof(ValueObjectMarkerAttribute), inherit: false));

        new MarkedValue(1, "a").ShouldBeEquivalentTo(new MarkedValue(1, "b"), options);
        var ex = Should.Throw<ShouldAssertException>(() =>
            new MarkedValue(1, "a").ShouldBeEquivalentTo(new MarkedValue(2, "a"), options));
        ex.Message.ShouldContain("the equality rule for MarkedValue says they are not equal");

        // Unmarked types are still compared member by member.
        Should.Throw<ShouldAssertException>(() =>
            new CaseInsensitivePath("/api").ShouldBeEquivalentTo(new CaseInsensitivePath("/API"), options));
    }

    [Fact]
    public void ShouldOrderSpecificityAcrossClosedOpenGenericAndPredicateRules()
    {
        // Closed type beats open generic regardless of registration order.
        foreach (var options in new[]
                 {
                     new EquivalencyOptions()
                         .UseOwnEquality(typeof(OpenBase<>))
                         .UseEquality<OpenBase<int>>((_, _) => false),
                     new EquivalencyOptions()
                         .UseEquality<OpenBase<int>>((_, _) => false)
                         .UseOwnEquality(typeof(OpenBase<>)),
                 })
        {
            Should.Throw<ShouldAssertException>(() =>
                new OpenBase<int>(1, "a").ShouldBeEquivalentTo(new OpenBase<int>(1, "b"), options));
            new OpenBase<string>("k", "a").ShouldBeEquivalentTo(new OpenBase<string>("k", "b"), options);
        }

        // Open generic beats predicate regardless of registration order.
        foreach (var options in new[]
                 {
                     new EquivalencyOptions()
                         .UseOwnEquality(t => t == typeof(OpenBase<int>))
                         .UseEquality<OpenBase<int>>((_, _) => false),
                     new EquivalencyOptions()
                         .UseEquality<OpenBase<int>>((_, _) => false)
                         .UseOwnEquality(t => t == typeof(OpenBase<int>)),
                 })
        {
            Should.Throw<ShouldAssertException>(() =>
                new OpenBase<int>(1, "a").ShouldBeEquivalentTo(new OpenBase<int>(1, "b"), options));
        }

        // Open generic beats non-generic interface it implements, and derived open generic beats base open generic.
        foreach (var options in new[]
                 {
                     new EquivalencyOptions()
                         .UseEquality<IMarkerInterface>((_, _) => false)
                         .UseOwnEquality(typeof(OpenBase<>)),
                     new EquivalencyOptions()
                         .UseOwnEquality(typeof(OpenBase<>))
                         .UseEquality<IMarkerInterface>((_, _) => false),
                 })
        {
            new OpenBase<int>(1, "a").ShouldBeEquivalentTo(new OpenBase<int>(1, "b"), options);
        }

        foreach (var options in new[]
                 {
                     new EquivalencyOptions()
                         .UseOwnEquality(typeof(OpenBase<>))
                         .UseOwnEquality(typeof(DerivedOpenGeneric<>)),
                     new EquivalencyOptions()
                         .UseOwnEquality(typeof(DerivedOpenGeneric<>))
                         .UseOwnEquality(typeof(OpenBase<>)),
                 })
        {
            var ex = Should.Throw<ShouldAssertException>(() =>
                new DerivedOpenGeneric<int>(1, "a").ShouldBeEquivalentTo(new DerivedOpenGeneric<int>(2, "a"), options));
            ex.Message.ShouldContain("the equality rule for DerivedOpenGeneric<T> says they are not equal");
        }

        // Predicate beats object catch-all regardless of registration order.
        foreach (var options in new[]
                 {
                     new EquivalencyOptions()
                         .UseEquality<object>((_, _) => false)
                         .UseOwnEquality(t => t == typeof(CaseInsensitivePath)),
                     new EquivalencyOptions()
                         .UseOwnEquality(t => t == typeof(CaseInsensitivePath))
                         .UseEquality<object>((_, _) => false),
                 })
        {
            new CaseInsensitivePath("/a").ShouldBeEquivalentTo(new CaseInsensitivePath("/A"), options);
        }
    }

    [Fact]
    public void ShouldChainOptionsAndValidateArguments()
    {
        var options = new EquivalencyOptions();
        options.UseOwnEquality<CaseInsensitivePath>().ShouldBeSameAs(options);
        options.UseOwnEquality(typeof(OpenBase<>)).ShouldBeSameAs(options);
        options.UseOwnEquality(_ => false).ShouldBeSameAs(options);

        Should.Throw<ArgumentNullException>(() => options.UseOwnEquality((Type)null!))
            .ParamName.ShouldBe("type");
        Should.Throw<ArgumentNullException>(() => options.UseOwnEquality((Func<Type, bool>)null!))
            .ParamName.ShouldBe("predicate");
        Should.Throw<ArgumentNullException>(() => ShouldlyConfiguration.UseOwnEquality((Type)null!))
            .ParamName.ShouldBe("type");
        Should.Throw<ArgumentNullException>(() => ShouldlyConfiguration.UseOwnEquality((Func<Type, bool>)null!))
            .ParamName.ShouldBe("predicate");

        var partiallyConstructed = typeof(ThrowingGetterScenario.Result<,>)
            .MakeGenericType(typeof(int), typeof(ThrowingGetterScenario.Result<,>).GetGenericArguments()[1]);
        Should.Throw<ArgumentException>(() => options.UseOwnEquality(partiallyConstructed))
            .ParamName.ShouldBe("type");
        Should.Throw<ArgumentException>(() => options.UseOwnEquality(typeof(OpenBase<>).GetGenericArguments()[0]))
            .ParamName.ShouldBe("type");
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
    private sealed class ValueObjectMarkerAttribute : Attribute;

    private interface IMarkerInterface;

    private interface IOpenTagged<T>
    {
        T Id { get; }
    }

    internal sealed class CaseInsensitivePath(string value) : IEquatable<CaseInsensitivePath>
    {
        public string Value { get; } = value;

        public bool Equals(CaseInsensitivePath? other) =>
            other is not null && string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);

        public override bool Equals(object? obj) => obj is CaseInsensitivePath other && Equals(other);
        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Value);
    }

    private sealed class EquatableOnly(int id, string note) : IEquatable<EquatableOnly>
    {
        public int Id { get; } = id;
        public string Note { get; } = note;

        public bool Equals(EquatableOnly? other) => other is not null && Id == other.Id;
    }

    private class OpenBase<T>(T key, string detail) : IMarkerInterface
    {
        public T Key { get; } = key;
        public string Detail { get; } = detail;

        public override bool Equals(object? obj) =>
            obj is OpenBase<T> other && System.Collections.Generic.EqualityComparer<T>.Default.Equals(Key, other.Key);

        public override int GetHashCode() => Key?.GetHashCode() ?? 0;
    }

    private sealed class DerivedOpenGeneric<T>(T key, string detail) : OpenBase<T>(key, detail);

    private sealed class DerivedFromOpenBase(int key, string detail) : OpenBase<int>(key, detail);

    private sealed class TaggedValue<T>(T id, string label) : IOpenTagged<T>
    {
        public T Id { get; } = id;
        public string Label { get; } = label;

        public override bool Equals(object? obj) =>
            obj is TaggedValue<T> other && System.Collections.Generic.EqualityComparer<T>.Default.Equals(Id, other.Id);

        public override int GetHashCode() => Id?.GetHashCode() ?? 0;
    }

    [ValueObjectMarker]
    private sealed class MarkedValue(int id, string tag)
    {
        public int Id { get; } = id;
        public string Tag { get; } = tag;

        public override bool Equals(object? obj) => obj is MarkedValue other && Id == other.Id;
        public override int GetHashCode() => Id;
    }
}
