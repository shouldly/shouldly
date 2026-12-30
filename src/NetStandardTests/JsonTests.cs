using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NetStandardTests;

/// <summary>
/// The netstandard2.0 build compares System.Text.Json's values as JSON by reflection (#1534). The tests of the .NET
/// build, linked into this project, cover most of it.
/// </summary>
public class JsonTests
{
    private static JsonNode Node(string json) => JsonNode.Parse(json)!;

    private static Dictionary<string, object> Deserialized(string json) => JsonSerializer.Deserialize<Dictionary<string, object>>(json)!;

    // Without this the tests would pass for the wrong build.
    [Fact]
    public void ShouldlyIsItsNetStandardBuild() =>
        typeof(ShouldlyConfiguration).Assembly
            .GetCustomAttributes(typeof(TargetFrameworkAttribute), false)
            .Cast<TargetFrameworkAttribute>()
            .ShouldHaveSingleItem()
            .FrameworkName.ShouldBe(".NETStandard,Version=v2.0");

    [Fact]
    public void ADeserializedDictionaryIsComparedAsJson()
    {
        Deserialized("""{"a":1}""").ShouldBeEquivalentTo(Deserialized("""{"a":1}"""));
        Should.Throw<ShouldAssertException>(() => Deserialized("""{"a":1}""").ShouldBeEquivalentTo(Deserialized("""{"a":2}""")));
    }

    [Fact]
    public void JsonIsComparedAsJsonInAnyOrder()
    {
        var options = new EquivalencyOptions { IgnoreOrder = true };

        new[] { Node("1"), Node("[2]") }.ShouldBeEquivalentTo(new[] { Node("[2]"), Node("1") }, options);
        Should.Throw<ShouldAssertException>(() => new[] { Node("1") }.ShouldBeEquivalentTo(new[] { Node("2") }, options));
    }

    [Fact]
    public void UnsetElementsAreEquivalent() =>
        default(JsonElement).ShouldBeEquivalentTo(default(JsonElement));

    [Fact]
    public void ARuleDecidesFirst() =>
        Node("1").ShouldBeEquivalentTo(Node("2"), new EquivalencyOptions().UseEquality<JsonNode>((_, _) => true));

    [Fact]
    public void AnExceptionFromAValueInANodeIsItsOwn() =>
        Should.Throw<DivideByZeroException>(() => JsonValue.Create(new Throws())!.ShouldBe(JsonValue.Create(new Throws())));

    private sealed class Throws
    {
        public int Value => throw new DivideByZeroException();
    }
}
