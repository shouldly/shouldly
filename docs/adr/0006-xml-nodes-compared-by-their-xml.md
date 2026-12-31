---
status: accepted
---

# XML nodes are compared by the XML they write

An `XmlNode` enumerates its child nodes, and a text node has none. So by their items any two documents that nest the same way were equal, and `<r>a</r>` passed `ShouldBe` against `<z>b</z>` ([#1578](https://github.com/shouldly/shouldly/issues/1578)).

.NET has no method that compares two of them. But a node can write itself, so two nodes are equal when they are of the same kind and namespace, and their `OuterXml` is the same.

## Consequences

- **There is nothing to add**, in any language, on any framework. A rule registered for `XmlNode` still decides first.
- **It is strict.** The order of attributes counts, and so do comments, namespace prefixes, the XML declaration, and `<a />` against `<a></a>`. Whitespace that only lays out elements doesn't, unless the document was loaded with `PreserveWhitespace` or `xml:space="preserve"` applies to it. Anything looser means choosing what in a document matters, which is for the test to say, with a rule.
- **A node is a single value**, as JSON is. It never equals a list of its child nodes, which has neither its name nor its attributes.
- **An `XmlEntity` or `XmlNotation` can't be compared without a rule.** Their `OuterXml` is always empty, so comparing two throws. Their contents are no way out: .NET fails to read some entities' child nodes, then says there are none.
- **LINQ to XML isn't covered.** An `XElement` is no collection, so it never passed by its shape. `ShouldBe` compares two by reference, until `XNode.DeepEquals` is registered.

## Considered options

- **Treat it as opaque**, like a `Stream`. Rejected: `ShouldBe` then compares by reference, so two documents that hold the same XML fail it, and pass `ShouldNotBe` without a word. That is why [#1574](https://github.com/shouldly/shouldly/pull/1574) was rejected for Newtonsoft.Json.
- **Throw, with a message that gives the rule to register.** Rejected as in [0004](0004-newtonsoft-tokens-compared-by-deepequals.md): nearly everybody would add the same line.
- **Convert both to LINQ to XML, and call `XNode.DeepEquals`.** Rejected: it is as strict, but for the XML declaration, and an attribute or a text node has to be wrapped in an element first.
