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

        message.ShouldContain($"Put [GenerateEquivalencyShape] on the private:{Environment.NewLine}Tests+Hidden");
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
        message.ShouldContain($"Put on the class that the private type is in:{Environment.NewLine}{attribute}");
        message.ShouldNotContain("[assembly:");

        Compare(code.Replace("MARK", attribute)).ShouldBeNull();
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

    // Going on after the first missing shape must read each value once, as a sequence may only be readable once.
    [Fact]
    public void ReadsEachMemberOnce() =>
        Compare("""
            public class Order
            {
                private int _reads;
                public object Line => ++_reads == 1 ? new Line() : throw new InvalidOperationException("read again");
            }
            public class Line { public int Id { get; set; } }
            public class Tests { public static object Create() => new Order(); }
            """).ShouldNotBeNull().ShouldContain("typeof(Line)");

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
