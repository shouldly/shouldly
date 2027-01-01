using System.Collections.Specialized;
using System.Text.Json.Nodes;
using System.Web;
using System.Xml;
using Newtonsoft.Json.Linq;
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
Passes("XML", () => Xml("<a>1</a>").ShouldBeEquivalentTo(Xml("<a>1</a>")));
Fails("XML", "<b>2</b>", () => Xml("<a>1</a>").ShouldBeEquivalentTo(Xml("<b>2</b>")));
Passes("a query string", () => HttpUtility.ParseQueryString("a=1&b=2").ShouldBeEquivalentTo(HttpUtility.ParseQueryString("b=2&a=1")));
Fails("a query string", "[\"a\"]", () => HttpUtility.ParseQueryString("a=1").ShouldBeEquivalentTo(HttpUtility.ParseQueryString("a=2")));
Fails("a query string, with ShouldBe", "[\"a\"] should be [\"2\"] but was [\"1\"]", () => HttpUtility.ParseQueryString("a=1").ShouldBe(HttpUtility.ParseQueryString("a=2")));
Fails("a query string and a list", "Expected", () => HttpUtility.ParseQueryString("a=1").ShouldBeEquivalentTo(new[] { "a" }));
Fails("a type of NameValueCollection", "[\"a\"]", () => new Headers { ["a"] = "1" }.ShouldBeEquivalentTo(new Headers { ["a"] = "2" }));
// Shouldly calls JToken.DeepEquals by name, and nothing here refers to it, so the trimmer has to have understood that.
Passes("Newtonsoft.Json", () => JToken.Parse("""{"a":1}""").ShouldBe(JToken.Parse("""{ "a": 1 }""")));
Fails("Newtonsoft.Json", "should be", () => JToken.Parse("""{"a":1}""")["a"].ShouldBe(2));
Fails("a derived type", "Radius", () => new List<Shape> { new Circle { Radius = 1 } }.ShouldBeEquivalentTo(new List<Shape> { new Circle { Radius = 2 } }));
Fails("an exception", "Message", () => new Result(new InvalidOperationException("a")).ShouldBeEquivalentTo(new Result(new InvalidOperationException("b"))));

// With reflection, these two pass under NativeAOT when they should fail.
Fails("the key of a grouping", "Key", () => new[] { "a" }.GroupBy(word => word[0]).ShouldBeEquivalentTo(new[] { "a" }.GroupBy(_ => 'z')));
Fails("a member of a type of list", "Total", () => new Page { Total = 1 }.ShouldBeEquivalentTo(new Page { Total = 2 }));

Passes("a struct with a computed member of its own type", () => new Vector(3, 4).ShouldBeEquivalentTo(new Vector(3, 4)));
Fails("a struct with a computed member of its own type", "Y [System.Double]", () => new Vector(3, 4).ShouldBeEquivalentTo(new Vector(3, 5)));
Fails("values that nest without end", "Stopped comparing at", () => new Endless(1).ShouldBeEquivalentTo(new Endless(1)));

// Read through .NET 11's IUnion.
Passes("a union", () => Pet("Rex").ShouldBe(new Dog("Rex")));
Fails("a union", "Dog { Name = Rex }", () => Pet("Rex").ShouldBe(new Dog("Fido")));
Passes("the type of what a union holds", () => Pet("Rex").ShouldBeOfType<Dog>().Name.ShouldBe("Rex"));
Fails("the type of what a union holds", "Dog", () => Pet("Rex").ShouldNotBeOfType<Dog>());
Fails("what a union is assignable to", "Animal", () => Pet("Rex").ShouldNotBeAssignableTo<Animal>());
Passes("an empty union", () => ((Pet?)default(Pet)).ShouldBeNull());
Passes("a union member", () => new Owner(Pet("Rex")).ShouldBeEquivalentTo(new Owner(Pet("Rex"))));
Fails("a union member", "Name [System.String]", () => new Owner(Pet("Rex")).ShouldBeEquivalentTo(new Owner(Pet("Fido"))));
Fails("a union member that holds another type", "Pet", () => new Owner(Pet("Rex")).ShouldBeEquivalentTo(new Owner(new Fish { Fins = 2 })));

// Without IUnion, read by generated code.
Passes("a hand-written union", () => new Outcome("done").ShouldBeEquivalentTo(new Outcome("done")));
Fails("a hand-written union", "\"done\"", () => new Outcome("done").ShouldBe(new Outcome("failed")));
Fails("the type of what a hand-written union holds", "System.String", () => new Outcome("done").ShouldNotBeOfType<string>());
Throws<NotSupportedException>("a hand-written union no call mentions", "[GenerateEquivalencyShape]", () => new UnknownOutcome("done").ShouldNotBeOfType<string>());

// Obsolete, but as safe to trim as ShouldSatisfy: nothing walks the stack here, so the failure starts with the value.
#pragma warning disable CS0618
Fails("ShouldSatisfyAllConditions", "Address { Street = Main Street", () => new Address("Main Street", 1).ShouldSatisfyAllConditions(() => 1.ShouldBe(2)));
Fails("ShouldSatisfyAllConditions, with a message", "context", () => new Circle().ShouldSatisfyAllConditions("context", () => 1.ShouldBe(2)));
Fails("ShouldSatisfyAllConditions, given the value", "should be", () => new Circle { Radius = 1 }.ShouldSatisfyAllConditions(circle => circle.Radius.ShouldBe(2)));
Fails("ShouldSatisfyAllConditions, given the value, with a message", "context", () => new Circle { Radius = 1 }.ShouldSatisfyAllConditions("context", circle => circle.Radius.ShouldBe(2)));
#pragma warning restore CS0618

PrivateTypes.Test(Passes, Fails);

var unknown = Unknown.Create();
Throws<NotSupportedException>("a type no call mentions", "[assembly: GenerateEquivalencyShape(typeof(Unknown))]", () => unknown.ShouldBeEquivalentTo(Unknown.Create()));
Throws<NotSupportedException>("two types no call mentions", "typeof(AlsoUnknown)", () => new[] { unknown, AlsoUnknown.Create() }.ShouldBeEquivalentTo(new[] { Unknown.Create(), AlsoUnknown.Create() }));
Throws<NotSupportedException>("types that can't be listed once trimmed", "can't be listed in a trimmed app", () => unknown.ShouldBeEquivalentTo(Unknown.Create()));

Console.WriteLine(failures == 0 ? "Every check passed." : $"{failures} failed.");
return failures;

static Pet Pet(string name) => new Dog(name);

static XmlDocument Xml(string xml)
{
    var document = new XmlDocument();
    document.LoadXml(xml);
    return document;
}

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

internal class Headers : NameValueCollection;

internal record Result(Exception? Error);

internal readonly record struct Vector(double X, double Y)
{
    public double Length => Math.Sqrt(X * X + Y * Y);
    public Vector Normalized => new(X / Length, Y / Length);
}

internal class Endless(int n)
{
    public int N => n;
    public Endless Next => new(n + 1);
}

internal abstract record Animal(string Name);

internal record Dog(string Name) : Animal(Name);

internal class Fish
{
    public int Fins { get; set; }
}

internal union Pet(Dog, Fish);

internal record Owner(Pet Pet);

[System.Runtime.CompilerServices.Union]
internal sealed class Outcome(string? value)
{
    public object? Value => value;
}

[System.Runtime.CompilerServices.Union]
internal sealed class UnknownOutcome(string? value)
{
    public object? Value => value;
}

internal class Unknown
{
    public int Id { get; set; }

    public static object Create() => new Unknown { Id = 1 };
}

internal class AlsoUnknown
{
    public int Id { get; set; }

    public static object Create() => new AlsoUnknown { Id = 1 };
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
