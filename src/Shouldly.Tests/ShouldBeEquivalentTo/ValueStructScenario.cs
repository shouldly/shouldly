using System.Collections;
using System.Globalization;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

/// <summary>
/// A type of the user's is compared member by member whether it is a class or a struct, a record or not, and whatever
/// its <c>Equals</c> says. Only an equality rule, a type with no public members, or a type that ships with .NET is
/// compared by its own equality.
/// </summary>
public class ValueStructScenario
{
    [Fact]
    public void StructEqualByPartOfItsStateFailsWhenAnotherMemberDiffers()
    {
        var exception = Should.Throw<ShouldAssertException>(() =>
            new TicketRef(1, "a").ShouldBeEquivalentTo(new TicketRef(1, "b")));
        exception.Message.ShouldContain(nameof(TicketRef.Title));
        exception.Message.ShouldContain("TicketRef's own equality says");

        Should.Throw<ShouldAssertException>(() =>
            new IdRecordStruct(1, "a").ShouldBeEquivalentTo(new IdRecordStruct(1, "b")));
    }

    // PathString ignores case, and a UnitsNet length its unit. The members differ, so the comparison fails, and says
    // which rule would compare the type by its own equality.
    [Fact]
    public void StructWhoseEqualsIsLooserThanItsMembersIsComparedByItWithARule()
    {
        Should.Throw<ShouldAssertException>(() =>
                new PathStringLike("/api/users").ShouldBeEquivalentTo(new PathStringLike("/API/USERS")))
            .Message.ShouldContain("ShouldlyConfiguration.UseEquality<PathStringLike>((expected, actual) => expected.Equals(actual))");
        Should.Throw<ShouldAssertException>(() =>
            LengthLike.FromMeters(1).ShouldBeEquivalentTo(LengthLike.FromCentimeters(100)));

        var byOwnEquality = new EquivalencyOptions()
            .UseEquality<PathStringLike>((expected, actual) => expected.Equals(actual))
            .UseEquality<LengthLike>((expected, actual) => expected.Equals(actual));

        new { Path = new PathStringLike("/api/users"), Distance = LengthLike.FromMeters(1) }.ShouldBeEquivalentTo(
            new { Path = new PathStringLike("/API/USERS"), Distance = LengthLike.FromCentimeters(100) },
            byOwnEquality);
        Should.Throw<ShouldAssertException>(() =>
            LengthLike.FromMeters(1).ShouldBeEquivalentTo(LengthLike.FromMeters(2), byOwnEquality));
    }

    [Fact]
    public void StructWithManyViewsOfOneValueFailsOnce()
    {
        var jan1 = new LocalDateLike(2026, 1, 1);
        jan1.ShouldBeEquivalentTo(new LocalDateLike(2026, 1, 1));

        var exception = Should.Throw<ShouldAssertException>(() => jan1.ShouldBeEquivalentTo(new LocalDateLike(2026, 2, 2)));
        exception.Message.ShouldNotContain("differences");
        exception.Message.ShouldContain("2026-02-02");
        exception.Message.ShouldContain("2026-01-01");
    }

    // The struct's own Equals compares the list by reference.
    [Fact]
    public void CollectionInsideAStructWithItsOwnEqualsIsComparedByItsItems()
    {
        new TaggedStruct(1, ["a", "b"]).ShouldBeEquivalentTo(new TaggedStruct(1, ["a", "b"]));

        Should.Throw<ShouldAssertException>(() =>
                new TaggedStruct(1, ["a", "b"]).ShouldBeEquivalentTo(new TaggedStruct(1, ["a", "c"])))
            .Message.ShouldContain("Element [1]");
    }

    [Fact]
    public void OptionsReachInsideAStructWithItsOwnEquals()
    {
        new PriceQuote(9.999m, "USD", default).ShouldBeEquivalentTo(
            new PriceQuote(10m, "USD", default),
            new EquivalencyOptions().UseEquality<decimal>((expected, actual) => Math.Abs(expected - actual) < 0.01m));

        new TaggedStruct(1, ["a", "b"]).ShouldBeEquivalentTo(
            new TaggedStruct(1, ["b", "a"]),
            new EquivalencyOptions { IgnoreOrder = true });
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
        // A struct that implements IEnumerable and IEquatable<T> is compared by its items, not by its own Equals.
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
    public void MembersToIgnoreReachesInsideAStructWithItsOwnEquals()
    {
        var t1 = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        var actual = new PriceQuote(10.50m, "USD", t1);
        var expected = new PriceQuote(10.50m, "USD", t2);

        Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(expected));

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
    public void IgnoringEveryMemberOfAStructFailsVacuousGuard()
    {
        var ignoreValue = new EquivalencyOptions { MembersToIgnore = { nameof(OrderId.Value) } };

        var exception = Should.Throw<ShouldAssertException>(() =>
            new OrderId(1).ShouldBeEquivalentTo(new OrderId(2), ignoreValue));

        exception.Message.ShouldContain("Found no public members to compare on");
    }

    [Fact]
    public void AnonymousSubsetExpectationComparesMembersOfAStruct()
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

    public readonly struct TicketRef(int id, string title) : IEquatable<TicketRef>
    {
        public int Id { get; } = id;
        public string Title { get; } = title;

        public bool Equals(TicketRef other) => Id == other.Id;

        public override bool Equals(object? obj) => obj is TicketRef other && Equals(other);

        public override int GetHashCode() => Id;
    }

    public readonly struct TaggedStruct(int id, List<string> tags) : IEquatable<TaggedStruct>
    {
        public int Id { get; } = id;
        public List<string> Tags { get; } = tags;

        public bool Equals(TaggedStruct other) => Id == other.Id && ReferenceEquals(Tags, other.Tags);

        public override bool Equals(object? obj) => obj is TaggedStruct other && Equals(other);

        public override int GetHashCode() => Id;
    }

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

        // Reference-equality on backing array (worse than element-wise), which comparing by items never asks.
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
