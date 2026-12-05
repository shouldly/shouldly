using System.Collections;
using System.Globalization;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

/// <summary>
/// Strategy 2C: non-record value structs that explicitly define <see cref="object.Equals(object)"/> or
/// <see cref="IEquatable{T}"/> are compared as leaf values (using their own equality), while plain structs,
/// record structs, record classes, tuples, collection structs, and user classes (including DDD entities and
/// generated <see cref="IEquatable{T}"/> DTOs) are compared member by member.
/// </summary>
public class ValueStructScenario
{
    [Fact]
    public void PathStringLikeValueStructComparesByItsOwnEquality()
    {
        new PathStringLike("/api/users").ShouldBeEquivalentTo(new PathStringLike("/API/USERS"));
        new { Path = new PathStringLike("/api/users") }.ShouldBeEquivalentTo(new { Path = new PathStringLike("/API/USERS") });

        var exception = Should.Throw<ShouldAssertException>(() =>
            new PathStringLike("/api/users").ShouldBeEquivalentTo(new PathStringLike("/api/orders")));

        exception.Message.ShouldNotContain("found 2 differences");
        exception.Message.ShouldContain("/api/orders");
        exception.Message.ShouldContain("/api/users");
    }

    [Fact]
    public void UnitsNetLikeMultiPropertyValueStructComparesByItsOwnEquality()
    {
        // 1 m == 100 cm even though Value (1 vs 100) and Unit (Meter vs Centimeter) differ.
        LengthLike.FromMeters(1).ShouldBeEquivalentTo(LengthLike.FromCentimeters(100));
        new { Distance = LengthLike.FromMeters(1) }.ShouldBeEquivalentTo(new { Distance = LengthLike.FromCentimeters(100) });

        // Unequal quantities fail once as a leaf value, not across all computed unit-conversion properties.
        var exception = Should.Throw<ShouldAssertException>(() =>
            LengthLike.FromMeters(1).ShouldBeEquivalentTo(LengthLike.FromMeters(2)));

        exception.Message.ShouldNotContain("differences");
        exception.Message.ShouldContain("2 m");
        exception.Message.ShouldContain("1 m");
    }

    [Fact]
    public void NodaTimeLikeValueStructComparesByItsOwnEquality()
    {
        var jan1 = new LocalDateLike(2026, 1, 1);
        var jan1Copy = new LocalDateLike(2026, 1, 1);
        var feb2 = new LocalDateLike(2026, 2, 2);

        jan1.ShouldBeEquivalentTo(jan1Copy);

        var exception = Should.Throw<ShouldAssertException>(() => jan1.ShouldBeEquivalentTo(feb2));
        exception.Message.ShouldNotContain("differences");
        exception.Message.ShouldContain("2026-02-02");
        exception.Message.ShouldContain("2026-01-01");
    }

    [Fact]
    public void ValueStructImplementingOnlyIEquatableComparesByIEquatable()
    {
        // Implements IEquatable<T> without overriding object.Equals; ValueType.Equals would be case-sensitive.
        new CaseInsensitiveCode("abc").ShouldBeEquivalentTo(new CaseInsensitiveCode("ABC"));
        Should.Throw<ShouldAssertException>(() =>
            new CaseInsensitiveCode("abc").ShouldBeEquivalentTo(new CaseInsensitiveCode("xyz")));
    }

    [Fact]
    public void PlainStructWithoutCustomEqualsComparesMemberByMember()
    {
        // ValueType.Equals compares List<int> by reference; member-wise comparison walks the list.
        var actual = new PlainStructHolder { Id = 1, Tags = ["a", "b"] };
        var expected = new PlainStructHolder { Id = 1, Tags = ["a", "b"] };

        actual.ShouldBeEquivalentTo(expected);

        var exception = Should.Throw<ShouldAssertException>(() =>
            actual.ShouldBeEquivalentTo(new PlainStructHolder { Id = 1, Tags = ["a", "c"] }));
        exception.Message.ShouldContain("Tags");
        exception.Message.ShouldContain("Element [1]");
    }

    [Fact]
    public void RecordStructComparesMemberByMember()
    {
        // A record struct's compiler-synthesized Equals compares List<string> by reference,
        // so ShouldBeEquivalentTo must still walk its members.
        var actual = new TagRecordStruct("group", ["a", "b"]);
        var expected = new TagRecordStruct("group", ["a", "b"]);

        actual.ShouldBeEquivalentTo(expected);

        var exception = Should.Throw<ShouldAssertException>(() =>
            actual.ShouldBeEquivalentTo(new TagRecordStruct("group", ["a", "c"])));
        exception.Message.ShouldContain("Tags");
        exception.Message.ShouldContain("Element [1]");
    }

    // A record struct that writes its own Equals(T) has said what makes two of it equal, as a value struct has.
    [Fact]
    public void RecordStructWithHandWrittenEqualsComparesByItsOwnEquality()
    {
        new IdRecordStruct(1, "a").ShouldBeEquivalentTo(new IdRecordStruct(1, "b"));

        Should.Throw<ShouldAssertException>(() =>
            new IdRecordStruct(1, "a").ShouldBeEquivalentTo(new IdRecordStruct(2, "a")));
    }

    [Fact]
    public void RecordClassComparesMemberByMember()
    {
        var actual = new TagRecordClass("group", ["a", "b"]);
        var expected = new TagRecordClass("group", ["a", "b"]);

        actual.ShouldBeEquivalentTo(expected);
        Should.Throw<ShouldAssertException>(() =>
            actual.ShouldBeEquivalentTo(new TagRecordClass("group", ["a", "c"])))
            .Message.ShouldContain("Element [1]");
    }

    [Fact]
    public void CollectionStructsAreStillComparedAsCollections()
    {
        // A struct that implements IEnumerable AND IEquatable<T> must still be compared as a Sequence, not a Leaf.
        new EquatableEnumerableStruct([1, 2, 3]).ShouldBeEquivalentTo(new EquatableEnumerableStruct([1, 2, 3]));
        new EquatableEnumerableStruct([1, 2, 3]).ShouldBeEquivalentTo(new[] { 1, 2, 3 });

        Should.Throw<ShouldAssertException>(() =>
            new EquatableEnumerableStruct([1, 2, 3]).ShouldBeEquivalentTo(new EquatableEnumerableStruct([1, 2, 4])))
            .Message.ShouldContain("Element [2]");
    }

    [Fact]
    public void DddEntityClassComparesMemberByMemberNotByIdEquals()
    {
        // Persisted entities with matching Id but different properties must fail (no silent false pass).
        var actual = new OrderEntity(id: 42, description: "Widget");
        var expected = new OrderEntity(id: 42, description: "Gadget");

        var exception = Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(expected));
        exception.Message.ShouldContain("Description");
        exception.Message.ShouldContain("OrderEntity's own equality says");

        // Transient entities (Id == 0) where Entity.Equals returns false still pass when members match.
        var transientActual = new OrderEntity(id: 0, description: "Draft");
        var transientExpected = new OrderEntity(id: 0, description: "Draft");
        transientActual.ShouldBeEquivalentTo(transientExpected);
    }

    [Fact]
    public void OpenApiOrProtobufLikeEquatableClassComparesMemberByMember()
    {
        // Generated API/Protobuf models implement IEquatable<T> + override Equals(object), often with
        // collection properties compared by reference or sequence rules. ShouldBeEquivalentTo walks members
        // and reports exact differing member paths.
        var actual = new ApiTokenModel { Id = "tok_1", Scopes = ["read", "write"] };
        var expected = new ApiTokenModel { Id = "tok_1", Scopes = ["read", "write"] };

        actual.ShouldBeEquivalentTo(expected);

        var exception = Should.Throw<ShouldAssertException>(() =>
            actual.ShouldBeEquivalentTo(new ApiTokenModel { Id = "tok_1", Scopes = ["read", "admin"] }));
        exception.Message.ShouldContain("Scopes");
        exception.Message.ShouldContain("Element [1]");
    }

    [Fact]
    public void MembersToIgnoreOnValueStructFallsBackToMemberWiseComparison()
    {
        var t1 = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        var actual = new PriceQuote(10.50m, "USD", t1);
        var expected = new PriceQuote(10.50m, "USD", t2);

        // Without MembersToIgnore, PriceQuote is compared as a Leaf via Equals -> fails because QuotedAt differs.
        Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(expected));

        // With MembersToIgnore naming QuotedAt, ShouldBeEquivalentTo does NOT silently swallow the exclusion:
        // it falls back to member-wise comparison, skipping QuotedAt and comparing Amount and Currency.
        var ignoreQuotedAt = new EquivalencyOptions { MembersToIgnore = { nameof(PriceQuote.QuotedAt) } };
        actual.ShouldBeEquivalentTo(expected, ignoreQuotedAt);
        new { Quote = actual }.ShouldBeEquivalentTo(new { Quote = expected }, ignoreQuotedAt);

        // A difference in a non-ignored member is still caught and reported at that member's path.
        var exception = Should.Throw<ShouldAssertException>(() =>
            new PriceQuote(10.50m, "USD", t1).ShouldBeEquivalentTo(new PriceQuote(99.00m, "USD", t2), ignoreQuotedAt));
        exception.Message.ShouldContain(nameof(PriceQuote.Amount));
        exception.Message.ShouldNotContain(nameof(PriceQuote.QuotedAt));
    }

    [Fact]
    public void MembersToIgnoreIgnoringEveryMemberOfAValueStructFailsVacuousGuard()
    {
        var ignoreValue = new EquivalencyOptions { MembersToIgnore = { nameof(OrderId.Value) } };

        var exception = Should.Throw<ShouldAssertException>(() =>
            new OrderId(1).ShouldBeEquivalentTo(new OrderId(2), ignoreValue));

        exception.Message.ShouldContain("Found no public members to compare on");
    }

    [Fact]
    public void AnonymousSubsetExpectationCanStillCompareMembersOfAValueStruct()
    {
        var actual = new PriceQuote(10.50m, "USD", new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));

        actual.ShouldBeEquivalentTo(new { Amount = 10.50m, Currency = "USD" });

        Should.Throw<ShouldAssertException>(() =>
            actual.ShouldBeEquivalentTo(new { Amount = 20.00m, Currency = "USD" }))
            .Message.ShouldContain("Amount");
    }

    [Fact]
    public void MembersToIgnoreDoesNotBreakBuiltInOrFrameworkLeafTypes()
    {
        // string has a public Length property, DateTime has Date, CultureInfo has Name.
        // Ignoring those names for outer domain objects must never degrade built-in/framework leaves.
        Should.Throw<ShouldAssertException>(() =>
            "abc".ShouldBeEquivalentTo("xyz", new EquivalencyOptions { MembersToIgnore = { nameof(string.Length) } }));

        new { Name = "one", Culture = CultureInfo.GetCultureInfo("en-GB") }
            .ShouldBeEquivalentTo(
                new { Name = "two", Culture = new CultureInfo("en-GB") },
                new EquivalencyOptions { MembersToIgnore = { "Name" } });

        var d1 = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var d2 = new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc);
        Should.Throw<ShouldAssertException>(() =>
            d1.ShouldBeEquivalentTo(d2, new EquivalencyOptions { MembersToIgnore = { nameof(DateTime.Date) } }));
    }

    [Fact]
    public void UserDefinedDelegateIsClassifiedAsLeaf()
    {
        CustomTransform a = static x => x + 1;
        CustomTransform b = static x => x + 2;

        a.ShouldBeEquivalentTo(a);
        Should.Throw<ShouldAssertException>(() => a.ShouldBeEquivalentTo(b))
            .Message.ShouldNotContain("Method");
    }

    public delegate int CustomTransform(int x);

    public readonly struct PathStringLike(string? value) : IEquatable<PathStringLike>
    {
        public string? Value { get; } = value;
        public bool HasValue => !string.IsNullOrEmpty(Value);

        public bool Equals(PathStringLike other) =>
            string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);

        public override bool Equals(object? obj) => obj is PathStringLike other && Equals(other);

        public override int GetHashCode() => Value is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(Value);

        public override string ToString() => Value ?? string.Empty;
    }

    public enum LengthUnit
    {
        Meter,
        Centimeter,
    }

    public readonly struct LengthLike : IEquatable<LengthLike>
    {
        private readonly double _meters;

        private LengthLike(double value, LengthUnit unit, double meters)
        {
            Value = value;
            Unit = unit;
            _meters = meters;
        }

        public static LengthLike FromMeters(double meters) => new(meters, LengthUnit.Meter, meters);

        public static LengthLike FromCentimeters(double centimeters) => new(centimeters, LengthUnit.Centimeter, centimeters / 100.0);

        public double Value { get; }
        public LengthUnit Unit { get; }
        public double Meters => _meters;
        public double Centimeters => _meters * 100.0;
        public double Millimeters => _meters * 1000.0;
        public double Feet => _meters / 0.3048;
        public double Inches => _meters / 0.0254;

        public bool Equals(LengthLike other) => _meters.Equals(other._meters);

        public override bool Equals(object? obj) => obj is LengthLike other && Equals(other);

        public override int GetHashCode() => _meters.GetHashCode();

        public override string ToString() => Unit == LengthUnit.Meter ? $"{Value:0.##} m" : $"{Value:0.##} cm";
    }

    public readonly struct LocalDateLike(int year, int month, int day) : IEquatable<LocalDateLike>
    {
        public int Year { get; } = year;
        public int Month { get; } = month;
        public int Day { get; } = day;
        public DayOfWeek DayOfWeek => new DateTime(Year, Month, Day).DayOfWeek;
        public int DayOfYear => new DateTime(Year, Month, Day).DayOfYear;

        public bool Equals(LocalDateLike other) => Year == other.Year && Month == other.Month && Day == other.Day;

        public override bool Equals(object? obj) => obj is LocalDateLike other && Equals(other);

        public override int GetHashCode() => (Year * 397 ^ Month) * 397 ^ Day;

        public override string ToString() => $"{Year:D4}-{Month:D2}-{Day:D2}";
    }

#pragma warning disable CA1067 // Intentionally implements IEquatable<T> without overriding Equals(object).
    public readonly struct CaseInsensitiveCode(string code) : IEquatable<CaseInsensitiveCode>
    {
        public string Code { get; } = code;

        public bool Equals(CaseInsensitiveCode other) =>
            string.Equals(Code, other.Code, StringComparison.OrdinalIgnoreCase);

        public override string ToString() => Code;
    }
#pragma warning restore CA1067

    public struct PlainStructHolder
    {
        public int Id { get; set; }
        public List<string> Tags { get; set; }
    }

    public readonly record struct TagRecordStruct(string Name, List<string> Tags);

    public sealed record TagRecordClass(string Name, List<string> Tags);

    public readonly record struct IdRecordStruct(int Id, string Name)
    {
        public bool Equals(IdRecordStruct other) => Id == other.Id;

        public override int GetHashCode() => Id;
    }

    public readonly struct EquatableEnumerableStruct(int[] items) : IEnumerable<int>, IEquatable<EquatableEnumerableStruct>
    {
        private readonly int[] _items = items;

        public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)_items).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        // Reference-equality on backing array (worse than element-wise), verifying Sequence beats Leaf.
        public bool Equals(EquatableEnumerableStruct other) => ReferenceEquals(_items, other._items);

        public override bool Equals(object? obj) => obj is EquatableEnumerableStruct other && Equals(other);

        public override int GetHashCode() => _items.GetHashCode();
    }

    public abstract class EntityBase<TId>(TId id) : IEquatable<EntityBase<TId>>
        where TId : struct, IEquatable<TId>
    {
        public TId Id { get; } = id;

        public bool Equals(EntityBase<TId>? other)
        {
            if (other is null)
                return false;
            if (ReferenceEquals(this, other))
                return true;
            if (Id.Equals(default) || other.Id.Equals(default))
                return false;
            return Id.Equals(other.Id);
        }

        public override bool Equals(object? obj) => obj is EntityBase<TId> other && Equals(other);

        public override int GetHashCode() => Id.GetHashCode();
    }

    public sealed class OrderEntity(int id, string description) : EntityBase<int>(id)
    {
        public string Description { get; } = description;
    }

    public sealed class ApiTokenModel : IEquatable<ApiTokenModel>
    {
        public string Id { get; set; } = "";
        public List<string> Scopes { get; set; } = [];

        public bool Equals(ApiTokenModel? other) =>
            other is not null &&
            Id == other.Id &&
            ReferenceEquals(Scopes, other.Scopes);

        public override bool Equals(object? obj) => obj is ApiTokenModel other && Equals(other);

        public override int GetHashCode() => Id.GetHashCode() * 397 ^ Scopes.GetHashCode();
    }

    public readonly struct PriceQuote(decimal amount, string currency, DateTime quotedAt) : IEquatable<PriceQuote>
    {
        public decimal Amount { get; } = amount;
        public string Currency { get; } = currency;
        public DateTime QuotedAt { get; } = quotedAt;

        public bool Equals(PriceQuote other) =>
            Amount == other.Amount &&
            Currency == other.Currency &&
            QuotedAt == other.QuotedAt;

        public override bool Equals(object? obj) => obj is PriceQuote other && Equals(other);

        public override int GetHashCode() => (Amount.GetHashCode() * 397 ^ Currency.GetHashCode()) * 397 ^ QuotedAt.GetHashCode();

        public override string ToString() => $"{Amount:0.00} {Currency} @ {QuotedAt:O}";
    }

    public readonly struct OrderId(int value) : IEquatable<OrderId>
    {
        public int Value { get; } = value;

        public bool Equals(OrderId other) => Value == other.Value;

        public override bool Equals(object? obj) => obj is OrderId other && Equals(other);

        public override int GetHashCode() => Value.GetHashCode();

        public override string ToString() => $"Order#{Value}";
    }
}
