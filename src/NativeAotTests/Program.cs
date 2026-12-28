using System.Collections;
using System.Text.Json.Nodes;
using Shouldly;

var failures = 0;

Passes("a graph", () => Order(quantity: 1).ShouldBeEquivalentTo(Order(quantity: 1)));
Fails("a graph", "Quantity", () => Order(quantity: 1).ShouldBeEquivalentTo(Order(quantity: 2)));
Passes("an anonymous type", () => Order(quantity: 1).ShouldBeEquivalentTo(new { Id = 1, Lines = new[] { new { Quantity = 1 } } }));
Fails("an anonymous type", "Quantity", () => Order(quantity: 1).ShouldBeEquivalentTo(new { Id = 1, Lines = new[] { new { Quantity = 2 } } }));
Passes("a set", () => new HashSet<int> { 1, 2 }.ShouldBeEquivalentTo(new List<int> { 2, 1 }));
Passes("a LINQ iterator", () => Enumerable.Range(1, 3).Select(i => i * 2).ShouldBeEquivalentTo(new[] { 2, 4, 6 }));
Passes("memory", () => new ReadOnlyMemory<int>([1, 2]).ShouldBeEquivalentTo(new[] { 1, 2 }));
Fails("memory of a class", "Quantity", () => Lines(quantity: 1).ShouldBeEquivalentTo(Lines(quantity: 2)));
Passes("JSON", () => JsonNode.Parse("""{"a":1}""")!.ShouldBeEquivalentTo(JsonNode.Parse("""{ "a": 1 }""")));
Fails("a derived type", "Radius", () => new List<Shape> { new Circle { Radius = 1 } }.ShouldBeEquivalentTo(new List<Shape> { new Circle { Radius = 2 } }));
Fails("an exception", "Message", () => new Result(new InvalidOperationException("a")).ShouldBeEquivalentTo(new Result(new InvalidOperationException("b"))));

// With reflection, these two pass under NativeAOT when they should fail.
Fails("the key of a grouping", "Key", () => new[] { "a" }.GroupBy(word => word[0]).ShouldBeEquivalentTo(new[] { "a" }.GroupBy(_ => 'z')));
Fails("a member of a type of list", "Total", () => new Page { Total = 1 }.ShouldBeEquivalentTo(new Page { Total = 2 }));

// Told apart from an ordinary collection by its interfaces, which trimming could remove. Without them, the ones that
// should fail would pass.
Passes("a tree node", () => new Branch("a").ShouldBe(new Branch("a")));
Fails("a tree node", "b", () => new Branch("a").ShouldBe(new Branch("b")));
Fails("a tree node in a list", "b", () => new[] { new Branch("a") }.ShouldContain(new Branch("b")));
Fails("a tree node as an object", "b", () => ((object)new Twig("a")).ShouldBe(new Twig("b")));
Fails("a tree node in a graph", "Anything", () => Holding(new Twig("a")).ShouldBeEquivalentTo(Holding(new Twig("b"))));

PrivateTypes.Test(Passes, Fails);

var unknown = Unknown.Create();
Throws<NotSupportedException>("a type no call mentions", "[GenerateEquivalencyShape]", () => unknown.ShouldBeEquivalentTo(Unknown.Create()));

Console.WriteLine(failures == 0 ? "Every check passed." : $"{failures} failed.");
return failures;

static Order Holding(object anything) => new() { Id = 1, Anything = anything };

static ReadOnlyMemory<Line> Lines(int quantity) => new[] { new Line { Quantity = quantity } };

static Order Order(int quantity) => new()
{
    Id = 1,
    Customer = new("Ann", new("Street", 1)),
    Lines = [new() { Sku = "a", Quantity = quantity }],
    Tags = new HashSet<string> { "b", "a" },
    Prices = new() { ["a"] = 1.5m },
    Placed = new DateTime(2020, 1, 1),
    Anything = new[] { 1, 2 }
};

void Passes(string what, Action assertion)
{
    try
    {
        assertion();
        Report(what, null);
    }
    catch (Exception exception)
    {
        Report(what, $"threw {exception}");
    }
}

void Fails(string what, string message, Action assertion) => Throws<ShouldAssertException>(what, message, assertion);

void Throws<TException>(string what, string message, Action assertion) where TException : Exception
{
    var name = $"{what}, {typeof(TException).Name}";
    try
    {
        assertion();
        Report(name, "threw nothing");
    }
    catch (TException exception) when (exception.Message.Contains(message))
    {
        Report(name, null);
    }
    catch (Exception exception)
    {
        Report(name, $"threw {exception}");
    }
}

void Report(string what, string? failure)
{
    Console.WriteLine(failure is null ? $"ok      {what}" : $"FAILED  {what}: {failure}");
    if (failure is not null)
        failures++;
}

internal class Order
{
    public int Id { get; set; }
    public Customer? Customer { get; set; }
    public List<Line>? Lines { get; set; }
    public ISet<string>? Tags { get; set; }
    public Dictionary<string, decimal>? Prices { get; set; }
    public DateTime Placed { get; set; }
    public object? Anything { get; set; }
}

internal record Customer(string Name, Address Address);

internal record struct Address(string Street, int Number);

internal class Line
{
    public string? Sku;
    public int Quantity { get; set; }
}

internal abstract class Shape;

internal class Circle : Shape
{
    public int Radius { get; set; }
}

internal class Page : List<int>
{
    public int Total { get; set; }
}

internal record Result(Exception? Error);

internal class Branch(string name) : IEnumerable<Branch>
{
    public IEnumerator<Branch> GetEnumerator() => Enumerable.Empty<Branch>().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override bool Equals(object? obj) => obj is Branch other && other.ToString() == ToString();

    public override int GetHashCode() => ToString().GetHashCode();

    public override string ToString() => name;
}

// Only ever held as an object, so nothing but Shouldly has a use for its interfaces.
internal class Twig(string name) : IEnumerable<Twig>
{
    public IEnumerator<Twig> GetEnumerator() => Enumerable.Empty<Twig>().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override bool Equals(object? obj) => obj is Twig other && other.ToString() == ToString();

    public override int GetHashCode() => ToString().GetHashCode();

    public override string ToString() => name;
}

internal class Unknown
{
    public int Id { get; set; }

    public static object Create() => new Unknown { Id = 1 };
}

/// <summary>What generated code can't name, and looks up instead. Trimming has to have kept it.</summary>
internal static class PrivateTypes
{
    public static void Test(Action<string, Action> passes, Action<string, string, Action> fails)
    {
        passes("a private type", () => Create(field: 1, inList: 1).ShouldBeEquivalentTo(Create(field: 1, inList: 1)));
        fails("a field of a private struct", "Field", () => Create(field: 1, inList: 1).ShouldBeEquivalentTo(Create(field: 2, inList: 1)));
        fails("a private struct in a list", "Property", () => Create(field: 1, inList: 1).ShouldBeEquivalentTo(Create(field: 1, inList: 2)));
        fails("a private generic type", "Property", () => new Generic<Struct> { Value = new() { Property = 1 } }.ShouldBeEquivalentTo(new Generic<Struct> { Value = new() { Property = 2 } }));
        fails("a tuple of a private struct", "Item2", () => (1, new Struct { Field = 1 }).ShouldBeEquivalentTo((1, new Struct { Field = 2 })));
    }

    private static Class Create(int field, int inList) =>
        new() { Value = new() { Field = field }, Values = [new() { Property = inList }] };

    private class Class
    {
        public Struct Value { get; set; }
        public List<Struct>? Values { get; set; }
    }

    private struct Struct
    {
        public int Property { get; set; }
        public int Field;
    }

    private class Generic<T>
    {
        public T? Value { get; set; }
    }
}
