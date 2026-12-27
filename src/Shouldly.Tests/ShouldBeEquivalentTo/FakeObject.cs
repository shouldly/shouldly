using System.Collections;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

public class FakeObject
{
    public int Id { get; set; }
    // ReSharper disable once NotAccessedField.Global
    public string? TitleField;
    public string? Name { get; set; }
    public FakeObject? Child { get; set; }
    public ICollection<string>? Colors { get; set; }
    public IEnumerable? Adjectives { get; set; }
}

public class IndexableObject
{
    private readonly Dictionary<int, string> _indexedStrings;
    public IndexableObject(IEnumerable<string> strings)
    {
        _indexedStrings =
            strings
                .Select((item, index) => new KeyValuePair<int, string>(index, item))
                .ToDictionary(x => x.Key, x => x.Value);
    }

    // Indexing is different to standard properties, in that indexing is a property that takes an argument.
    public string this[int index] => _indexedStrings[index];

    // Without at least one comparable member the vacuous-comparison guard would trip.
    public int Count => _indexedStrings.Count;
}