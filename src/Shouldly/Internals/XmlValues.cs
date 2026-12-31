using System.Xml;

namespace Shouldly.Internals;

/// <summary>
/// The XML nodes of <c>System.Xml</c>: an <see cref="XmlDocument"/>, an <see cref="XmlElement"/>, an
/// <see cref="XmlAttribute"/> and the other types derived from <see cref="XmlNode"/>. None defines equality, and each
/// enumerates its child nodes. A text node has none, so by their items any two nodes that nest the same way would be
/// equal, whatever their names and values. So <see cref="Equality"/> and <c>ShouldBeEquivalentTo</c> compare two of them
/// by the XML they write, as if an equality rule had been registered for them, and a failure message shows that XML.
/// </summary>
/// <remarks>
/// An equality rule registered for one of these types decides first. Like a JSON value, a node is a single value: it
/// never equals a list of its child nodes, which says nothing of its name or its attributes.
/// </remarks>
static class XmlValues
{
    public static bool IsXmlType(Type type) => typeof(XmlNode).IsAssignableFrom(type);

    public static bool IsXml(object value) => value is XmlNode;

    /// <summary>
    /// When both values are XML nodes, sets <paramref name="nodeType"/> to <see cref="XmlNode"/> and
    /// <paramref name="result"/> to whether they are the same kind of node and write the same XML, and returns <c>true</c>.
    /// </summary>
    public static bool TryEquals(object expected, object actual, [NotNullWhen(true)] out Type? nodeType, out bool result)
    {
        if (expected is not XmlNode expectedNode || actual is not XmlNode actualNode)
        {
            nodeType = null;
            result = false;
            return false;
        }

        nodeType = typeof(XmlNode);

        // The XML alone can't tell a text node that reads a="1" from an attribute, and an attribute writes its prefix
        // but not the namespace that stands for.
        result = expectedNode.NodeType == actualNode.NodeType &&
                 expectedNode.NamespaceURI == actualNode.NamespaceURI &&
                 expectedNode.OuterXml == actualNode.OuterXml;
        return true;
    }

    /// <summary>The XML of a node, or null when <paramref name="value"/> isn't one, or writes nothing.</summary>
    public static string? TextOf(object value) =>
        value is XmlNode { OuterXml: { Length: > 0 } xml } ? xml : null;
}
