using System.Xml;

namespace Shouldly.Tests.ShouldBe;

/// <summary>
/// <see cref="XmlNode"/>s, which are compared by the XML they write with no equality rule registered.
/// </summary>
public class XmlScenarios
{
    private static XmlDocument Xml(string xml)
    {
        var document = new XmlDocument();
        document.LoadXml(xml);
        return document;
    }

    private static XmlElement Element(string xml) => Xml(xml).DocumentElement!;

    private static XmlAttribute Attribute(string xml, string name) => Element(xml).Attributes[name]!;

    [Fact]
    public void NodesThatHoldTheSameXmlAreEqual()
    {
        Xml("<r>a</r>").ShouldBe(Xml("<r>a</r>"));
        Xml("<r><a/></r>").ShouldBe(Xml("<r>\n  <a />\n</r>"));
        Element("<r x='1'>a</r>").ShouldBe(Element("<r x='1'>a</r>"));
        Attribute("<r x='1'/>", "x").ShouldBe(Attribute("<z x='1'/>", "x"));
        Element("<r>a</r>").FirstChild.ShouldBe(Element("<z>a</z>").FirstChild);
        ((object)Xml("<r>a</r>")).ShouldBe(Xml("<r>a</r>"));
        new[] { Xml("<r>a</r>") }.ShouldBe([Xml("<r>a</r>")]);
        new[] { Xml("<r>a</r>") }.ShouldContain(Xml("<r>a</r>"));
        Xml("<r>a</r>").ShouldBeEquivalentTo(Xml("<r>a</r>"));
        new { Payload = Xml("<r>a</r>") }.ShouldBeEquivalentTo(new { Payload = Xml("<r>a</r>") });
        new XmlDocument().ShouldBe(new XmlDocument());
    }

    [Fact]
    public void NodesThatHoldOtherXmlAreNot()
    {
        Xml("<r>a</r>").ShouldNotBe(Xml("<z>b</z>"));
        new[] { Xml("<r>a</r>") }.ShouldNotContain(Xml("<r>b</r>"));
        new[] { Xml("<r>a</r>"), Xml("<r>b</r>") }.ShouldBeUnique();
    }

    // The assertions of #1578 come first. By the child nodes, almost all of these would pass.
    public static TheoryData<string, Action> Failures => new()
    {
        { "documents", () => Xml("<r>a</r>").ShouldBe(Xml("<z>b</z>")) },
        { "ShouldBeEquivalentTo", () => Xml("<r>a</r>").ShouldBeEquivalentTo(Xml("<z>b</z>")) },
        { "a name", () => Element("<r/>").ShouldBe(Element("<z/>")) },
        { "a text", () => Element("<r>a</r>").FirstChild.ShouldBe(Element("<r>b</r>").FirstChild) },
        { "an attribute's value", () => Element("<r x='1'/>").ShouldBe(Element("<r x='2'/>")) },
        { "an attribute", () => Attribute("<r x='1'/>", "x").ShouldBe(Attribute("<r x='2'/>", "x")) },
        { "an attribute's namespace", () => Attribute("<r xmlns:p='u' p:x='1'/>", "p:x").ShouldBe(Attribute("<r xmlns:p='v' p:x='1'/>", "p:x")) },
        { "declared as objects", () => ((object)Xml("<r>a</r>")).ShouldBe(Xml("<z>b</z>")) },
        { "a list's items", () => new[] { Xml("<r>a</r>") }.ShouldBe([Xml("<z>b</z>")]) },
        { "a list's items in any order", () => new[] { Xml("<r>a</r>") }.ShouldBe([Xml("<z>b</z>")], ignoreOrder: true) },
        { "a list of nodes", () => Element("<r>a</r>").ChildNodes.ShouldBe(Element("<r>b</r>").ChildNodes) },
        { "a member of an object graph", () => new { Payload = Xml("<r>a</r>") }.ShouldBeEquivalentTo(new { Payload = Xml("<z>b</z>") }) },
        { "ShouldContain", () => new[] { Xml("<r>a</r>") }.ShouldContain(Xml("<z>b</z>")) },

        // By their own equality, which is by reference, these would pass.
        { "ShouldNotBe", () => Xml("<r>a</r>").ShouldNotBe(Xml("<r>a</r>")) },
        { "ShouldNotContain", () => new[] { Xml("<r>a</r>") }.ShouldNotContain(Xml("<r>a</r>")) },
        { "ShouldBeUnique", () => new[] { Xml("<r>a</r>"), Xml("<r>a</r>") }.ShouldBeUnique() }
    };

    [Theory]
    [MemberData(nameof(Failures), DisableDiscoveryEnumeration = true)]
    public void AnAssertionThatDoesNotHoldFails(string what, Action assertion) =>
        Should.Throw<ShouldAssertException>(assertion, what);

    [Fact]
    public void NodesOfTwoKindsAreNotEqual()
    {
        object document = Xml("<r/>");
        document.ShouldNotBe(Element("<r/>"));

        object text = Xml("<r/>").CreateTextNode("x=\"1\"");
        text.ShouldNotBe(Attribute("<r x='1'/>", "x"));
    }

    [Fact]
    public void WhitespaceCountsWhereTheXmlSaysToPreserveIt()
    {
        Xml("<r><a/> <b/></r>").ShouldBe(Xml("<r><a/><b/></r>"));
        Xml("<r xml:space='preserve'><a/> <b/></r>").ShouldNotBe(Xml("<r xml:space='preserve'><a/><b/></r>"));
    }

    // Neither writes any XML, so by their XML any two entities would be equal.
    [Fact]
    public void EntitiesAndNotationsAreNotComparedWithoutARule()
    {
        static XmlDocumentType Declaring(string declaration) => Xml($"<!DOCTYPE r [{declaration}]><r/>").DocumentType!;
        static XmlNode Entity(string value) => Declaring($"<!ENTITY e '{value}'>").Entities.GetNamedItem("e")!;
        static XmlNode Notation(string id) => Declaring($"<!NOTATION n SYSTEM '{id}'>").Notations.GetNamedItem("n")!;

        Should.Throw<NotSupportedException>(() => Entity("a").ShouldBe(Entity("<x>1</x>")))
            .Message.ShouldContain("ShouldlyConfiguration.UseEquality<XmlEntity>(...);");
        Should.Throw<NotSupportedException>(() => Entity("a").ShouldNotBe(Entity("a")));
        Should.Throw<NotSupportedException>(() => Entity("a").ShouldBeEquivalentTo(Entity("b")));
        Should.Throw<NotSupportedException>(() => Notation("a").ShouldBe(Notation("b")));

        var entity = Entity("a");
        entity.ShouldBe(entity);
        entity.ShouldBeEquivalentTo(entity);

        // Of two kinds, they differ whatever they hold. The message can't read the child nodes of this entity.
        Should.Throw<ShouldAssertException>(() => Entity("<x>1</x>").ShouldBe(Element("<r/>")))
            .Message.ShouldContain("Entity e");

        Notation("a").ShouldBeEquivalentTo(Notation("a"),
            new EquivalencyOptions().UseEquality<XmlNotation>((expected, actual) => expected.SystemId == actual.SystemId));
        Declaring("<!ENTITY e 'a'>").ShouldNotBe(Declaring("<!ENTITY e 'b'>"));
    }

    [Fact]
    public void ANodeIsNotTheListOfItsChildNodes()
    {
        var element = Element("<r>a</r>");
        var children = element.ChildNodes.Cast<XmlNode>().ToList();

        ((object)element).ShouldNotBe(children);
        ((object)children).ShouldNotBe(element);
        ((object)Element("<r/>")).ShouldNotBe(new List<XmlNode>());
        Should.Throw<ShouldAssertException>(() => element.ShouldBeEquivalentTo(children));
        Should.Throw<ShouldAssertException>(() => children.ShouldBeEquivalentTo(element));
    }

    [Fact]
    public void ARuleInTheOptionsDecidesFirst()
    {
        var byName = new EquivalencyOptions().UseEquality<XmlNode>((expected, actual) => expected.FirstChild!.Name == actual.FirstChild!.Name);

        Xml("<r>a</r>").ShouldBeEquivalentTo(Xml("<r>b</r>"), byName);
        Should.Throw<ShouldAssertException>(() => Xml("<r>a</r>").ShouldBeEquivalentTo(Xml("<z>a</z>"), byName));
    }

    [Fact]
    public void AMessageShowsTheXml()
    {
        var actual = Xml("<r x='1'>a</r>");

        Verify.ShouldFail(() => actual.ShouldBe(Xml("<z>b</z>")),
            """
            actual
                should be
            <z>b</z>
                but was
            <r x="1">a</r>
            """);
    }

    [Fact]
    public void ShouldBeEquivalentToShowsTheXml()
    {
        var actual = Xml("<r>a</r>");

        var message = Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(Xml("<z>b</z>"))).Message;

        message.ShouldContain("<r>a</r>");
        message.ShouldContain("<z>b</z>");
    }
}
