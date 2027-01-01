using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Shouldly.SourceGeneration.Tests;

/// <summary>
/// What <c>ShouldBeEquivalentTo</c> says when shapes are missing, and whether doing as it says is enough. Each test
/// compares <c>Tests.Create()</c> with another through a helper that hides the types from the generator.
/// </summary>
public class MissingShapesTests
{
    private const string Helper = " public static class Helper { public static void Check(object actual, object expected, EquivalencyOptions options) => actual.ShouldBeEquivalentTo(expected, options); }";

    [Fact]
    public void NamesEveryMissingType() =>
        Compare("""
            namespace Shop
            {
                public abstract class Payment;
                public class Card : Payment { public object Issuer { get; set; } }
                public class Bank { public Address Address { get; set; } }
                public class Address { public string City { get; set; } }
                public class Order { public Payment Payment { get; set; } public Address Address { get; set; } }
            }
            public class Tests
            {
                public static object Create() => new Shop.Order { Address = new() { City = "Leeds" }, Payment = new Shop.Card { Issuer = new Shop.Bank { Address = new() } } };
            }
            """).ShouldBe("""
            ShouldBeEquivalentTo has no generated shape for Shop.Order or 2 other types in this comparison, and can't use reflection (the "Shouldly.Equivalency.IsReflectionEnabledByDefault" feature switch is off).

            Add to the test project:
            [assembly: GenerateEquivalencyShape(typeof(Shop.Order))]
            [assembly: GenerateEquivalencyShape(typeof(Shop.Card))]
            [assembly: GenerateEquivalencyShape(typeof(Shop.Bank))]
            """, StringCompareShould.IgnoreLineEndings);

    [Theory]
    [InlineData("new object[] { new Opened { Id = 1 }, new Closed { Reason = new Late { By = 2 } } }", 3)]
    [InlineData("new Closed { Reason = new Outer<int>.Inner<string>[] { new() { Item = new Late() } } }", 3)]
    [InlineData("new Dictionary<string, object> { [\"a\"] = new Opened(), [\"b\"] = (1, new Late()) }", 2)]
    [InlineData("new Closed { Reason = new[] { new Late { By = 1 } }.GroupBy(late => late.By) }", 2)]
    [InlineData("new Closed { Reason = new Names { new Late() } }", 3)]
    [InlineData("new Table { [1] = new() { Item = new() { Item = new() { Item = new() { Item = new() } } } } }", 2)]
    [InlineData("new Closed { Reason = new Keywords.@class.@event() }", 2)]
    [InlineData("new Closed { Reason = new First { Second = new() { Other = new Late() } } }", 3)]
    public void AsksForAllThatIsNeededAtOnce(string value, int attributes)
    {
        var code = $$"""
            public class Opened { public int Id { get; set; } }
            public class Closed { public object Reason { get; set; } }
            public class Late { public int By { get; set; } }
            public class Outer<T> { public class Inner<U> { public T Id { get; set; } public object Item { get; set; } } }
            public class Names : List<object> { public int Total { get; set; } }
            public class First { public Second Second { get; set; } }
            public class Box<T> { public T Item { get; set; } }
            public class Table : Dictionary<int, Box<Box<Box<Box<Box<Box<Box<Box<int>>>>>>>>>;
            namespace Keywords { public class @class { public class @event { public int Id { get; set; } } } }
            public class Second { public First First { get; set; } public object Other { get; set; } }
            public class Tests { public static object Create() => {{value}}; }
            """;

        foreach (var options in new[] { new EquivalencyOptions(), new EquivalencyOptions { IgnoreOrder = true } })
        {
            var asked = AttributesIn(Compare(code, options: options));
            asked.Count.ShouldBe(attributes);
            Compare(code, asked, options).ShouldBeNull();
        }
    }

    [Fact]
    public void SaysWhatToDoAboutATypeThatCannotBeNamedInAnAttribute()
    {
        var message = Compare("""
            public class Tests
            {
                private class Hidden { public object Anonymous { get; set; } }
                public static object Create() => new Hidden { Anonymous = new { Id = 1 } };
            }
            """).ShouldNotBeNull();

        message.ShouldContain($"Put [GenerateEquivalencyShape] on the private:{Environment.NewLine}Tests.Hidden");
        message.ShouldContain("Create the anonymous type in the call");
        message.ShouldNotContain("[assembly:");

        // A type marked where it is declared needs no attribute on the assembly.
        Compare("""
            public class Tests
            {
                [GenerateEquivalencyShape] private class Hidden { public int Id { get; set; } }
                public static object Create() => new Hidden { Id = 1 };
            }
            """).ShouldBeNull();
    }

    [Fact]
    public void SaysWhereToNameAPrivateGenericType()
    {
        const string code = """
            MARK public class Tests
            {
                private class Hidden<T> { public T Id { get; set; } }
                public static object Create() => new Hidden<int> { Id = 1 };
            }
            """;
        const string attribute = "[GenerateEquivalencyShape(typeof(Tests.Hidden<System.Int32>))]";

        var message = Compare(code.Replace("MARK", "")).ShouldNotBeNull();
        message.ShouldContain($"Put on a type where the private one can be named, such as the class it is in:{Environment.NewLine}{attribute}");
        message.ShouldNotContain("[assembly:");

        Compare(code.Replace("MARK", attribute)).ShouldBeNull();
    }

    [Fact]
    public void NamesAFileLocalTypeAsItsFileDoes()
    {
        const string code = "MARK public class Tests { public static object Create() => new Hidden<int> { Id = 1, Other = new Other() }; } " +
                            "file class Hidden<T> { public T Id { get; set; } public object Other { get; set; } } MARKOTHER file class Other { public int Id { get; set; } }";
        const string attribute = "[GenerateEquivalencyShape(typeof(Hidden<System.Int32>))]";

        var message = Compare(code.Replace("MARKOTHER", "").Replace("MARK", "")).ShouldNotBeNull();
        message.ShouldContain(Environment.NewLine + attribute);
        message.ShouldContain($"Put [GenerateEquivalencyShape] on the private:{Environment.NewLine}Other{Environment.NewLine}");

        Compare(code.Replace("MARKOTHER", "[GenerateEquivalencyShape]").Replace("MARK", attribute)).ShouldBeNull();
    }

    // The generator reads what a union can hold, and not its other members.
    [Fact]
    public void DoesNotTakeATypeToBeCoveredByAUnionThatHasAMemberOfIt()
    {
        const string code = """
            public class Order { public Pet Pet { get; set; } public object Other { get; set; } }
            [System.Runtime.CompilerServices.Union]
            public class Pet(string name) { public object Value => name; public Extra Extra => null; }
            public class Extra { public int Id { get; set; } }
            public class Tests { public static object Create() => new Order { Pet = new("Rex"), Other = new Extra() }; }
            """;

        var asked = AttributesIn(Compare(code));
        asked.Count.ShouldBe(2);
        Compare(code, asked).ShouldBeNull();
    }

    // The generator reads the type arguments of a nested interface, and not those of the type it is in.
    [Fact]
    public void DoesNotTakeATypeToBeCoveredByTheTypeThatANestedInterfaceIsIn()
    {
        const string code = """
            public class Order { public Outer<Late>.INested<Own> Nested { get; set; } public object Late { get; set; } public object Own { get; set; } }
            public class Outer<T> { public interface INested<U>; }
            public class Late { public int Id { get; set; } }
            public class Own { public int Id { get; set; } }
            public class Tests { public static object Create() => new Order { Late = new Late(), Own = new Own() }; }
            """;

        var asked = AttributesIn(Compare(code));
        asked.Count.ShouldBe(2);
        asked.ShouldContain("[assembly: GenerateEquivalencyShape(typeof(Late))]");
        Compare(code, asked).ShouldBeNull();
    }

    // Each of the two is its own partner, which needs no shape to know, though they are tried with each other first.
    [Theory]
    [InlineData("first, second", "second, first", 1)]
    [InlineData("first, second, new Late { By = 1 }", "second, new Late { By = 1 }, first", 2)]
    [InlineData("new Order { Items = first }, new Order { Items = second }", "new Order { Items = second }, new Order { Items = first }", 1)]
    [InlineData("new Order { Items = new object[] { first, second } }, 1", "1, new Order { Items = new object[] { second, first } }", 1)]
    public void DoesNotAskForATypeThatOnlyAnUnsuccessfulPairNeeded(string actual, string expected, int attributes)
    {
        var code = $$"""
            public class Order { public object Items { get; set; } }
            public class Late { public int By { get; set; } }
            public class Mock { public int Id { get; set; } }
            public class Tests
            {
                private static readonly Mock first = new() { Id = 1 }, second = new() { Id = 2 };
                private static int calls;
                public static object Create() => new Order { Items = calls++ == 0 ? new object[] { {{actual}} } : new object[] { {{expected}} } };
            }
            """;
        var options = new EquivalencyOptions { IgnoreOrder = true };

        var asked = AttributesIn(Compare(code, options: options));
        asked.Count.ShouldBe(attributes);
        asked.ShouldNotContain("[assembly: GenerateEquivalencyShape(typeof(Mock))]");
        Compare(code, asked, options).ShouldBeNull();
    }

    [Fact]
    public void SaysThatATypeMadeAtRunTimeCannotHaveAShape()
    {
        var type = RuntimeType.Deriving(typeof(object), "Mock", "Id", typeof(int));
        object Create() => RuntimeType.Create(type, "Id", 1);

        var message = Should.Throw<NotSupportedException>(() => Create().ShouldBeEquivalentTo(Create())).Message;
        message.ShouldContain("No shape can be generated for a type that C# code can't name.");
        message.ShouldContain($"{Environment.NewLine}Mock");
        message.ShouldNotContain("[assembly:");
    }

    // Reading the rest of the values to find what else is missing can fail in ways that have nothing to do with it.
    [Fact]
    public void IsNotHiddenByWhatGoesWrongLater() =>
        Compare("""
            public class Order { public IEnumerable<int> Lines { get { yield return 1; throw new InvalidOperationException("no more"); } } }
            public class Tests { public static object Create() => new Order(); }
            """).ShouldNotBeNull().ShouldContain("typeof(Order)");

    [Theory]
    [InlineData("new Order()")]
    [InlineData("new object[] { new Order() }")]
    public void IsNotHiddenByWhatGoesWrongLaterInAMatchInAnyOrder(string item) =>
        Compare($$"""
            public class Order { public IEnumerable<int> Lines { get { yield return 1; throw new InvalidOperationException("no more"); } } }
            public class Tests { public static object Create() => new object[] { {{item}} }; }
            """, options: new EquivalencyOptions { IgnoreOrder = true }).ShouldNotBeNull().ShouldContain("typeof(Order)");

    // Going on after the first missing shape must read each value once, as a sequence may only be readable once.
    [Fact]
    public void ReadsEachMemberOnce()
    {
        var message = Compare("""
            public class Order
            {
                private int _reads;
                public object Line => ++_reads == 1 ? new Line() : new ReadAgain();
            }
            public class Line { public int Id { get; set; } }
            public class ReadAgain { public int Id { get; set; } }
            public class Tests { public static object Create() => new Order(); }
            """).ShouldNotBeNull();

        message.ShouldContain("typeof(Line)");
        message.ShouldNotContain("ReadAgain");
    }

    private static List<string> AttributesIn(string? message) =>
        [.. Regex.Matches(message.ShouldNotBeNull(), @"^\[assembly: .*\]", RegexOptions.Multiline).Select(match => match.Value)];

    /// <summary>The message of the exception for missing shapes, or null when the comparison passes.</summary>
    private static string? Compare(string code, IEnumerable<string>? attributes = null, EquivalencyOptions? options = null)
    {
        var usings = TestCompilation.Usings + "using System.Linq;\n" + string.Join("\n", attributes ?? []) + "\n";
        var compilation = TestCompilation.Compile(code + Helper, usings: usings, assemblyName: "TestsOfMissingShapes");
        TestCompilation.CreateDriver().RunGeneratorsAndUpdateCompilation(compilation, out var generated, out var diagnostics, TestContext.Current.CancellationToken);
        generated.ShouldHaveNoErrors();
        diagnostics.ShouldBeEmpty();

        using var stream = new MemoryStream();
        generated.Emit(stream, cancellationToken: TestContext.Current.CancellationToken).Success.ShouldBeTrue();
        stream.Position = 0;
        var assembly = new AssemblyLoadContext(nameof(MissingShapesTests), isCollectible: true).LoadFromStream(stream);
        RuntimeHelpers.RunModuleConstructor(assembly.ManifestModule.ModuleHandle);

        var create = assembly.GetType("Tests")!.GetMethod("Create")!.CreateDelegate<Func<object>>();
        var check = assembly.GetType("Helper")!.GetMethod("Check")!.CreateDelegate<Action<object, object, EquivalencyOptions>>();
        try
        {
            check(create(), create(), options ?? new());
            return null;
        }
        catch (NotSupportedException exception)
        {
            return exception.Message;
        }
    }
}
