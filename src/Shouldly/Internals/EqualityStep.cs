namespace Shouldly.Internals;

/// <summary>
/// Which of Shouldly's own rules compares a pair of values. <see cref="EqualityComparer{T}"/> takes this step to decide
/// whether the two are equal, and a failure message reads the same step to say what decided, so the two can't
/// disagree about how a pair was compared.
/// </summary>
readonly struct EqualityStep
{
    private EqualityStep(EqualityStepKind kind, Type? ruleType = null, bool verdict = false,
        IEnumerable? expectedItems = null, IEnumerable? actualItems = null)
    {
        Kind = kind;
        RuleType = ruleType;
        Verdict = verdict;
        ExpectedItems = expectedItems;
        ActualItems = actualItems;
    }

    public EqualityStepKind Kind { get; }

    /// <summary>The type of the equality rule that compares them, when <see cref="Kind"/> is <see cref="EqualityStepKind.Rule"/>.</summary>
    public Type? RuleType { get; }

    /// <summary>
    /// Whether the rule, or the comparison as JSON, found them equal, when <see cref="Kind"/> is
    /// <see cref="EqualityStepKind.Rule"/> or <see cref="EqualityStepKind.Json"/>.
    /// </summary>
    public bool Verdict { get; }

    /// <summary>The expected value's items, when it is compared as a sequence or an unordered collection.</summary>
    public IEnumerable? ExpectedItems { get; }

    /// <summary>The actual value's items, when it is compared as a sequence or an unordered collection.</summary>
    public IEnumerable? ActualItems { get; }

    /// <summary>
    /// The step that compares two values that are neither null nor the same instance, in the order Shouldly takes
    /// them: an equality rule, then JSON, a union, a string, a number, a collection, a tuple, and last the type's own
    /// equality.
    /// </summary>
    public static EqualityStep For(object expected, object actual) =>
        // A registered equality rule decides before anything else, so a value it covers is never walked.
        ByRule(expected, actual) ?? Structural(expected, actual);

    /// <summary>
    /// The step <see cref="For"/> takes first: an equality rule that covers both values, or, when none does, two JSON
    /// values compared as JSON. Null when neither decides, for a comparison that walks the two its own way after.
    /// </summary>
    public static EqualityStep? ByRule(object expected, object actual) =>
        EqualityRules.TryDecide(expected, actual, out var ruleType, out var verdict)
            ? new(ruleType is null ? EqualityStepKind.Json : EqualityStepKind.Rule, ruleType, verdict)
            : null;

    /// <summary>
    /// Whether only one of the two is a string, only one is a <c>System.Text.Json</c> value, or only one is an
    /// <c>XmlNode</c>. Each is a single value, though it can be enumerated, so it is never walked against a collection
    /// of another kind: a string isn't a <c>char[]</c> or an empty dictionary, an empty <c>JsonArray</c> and an empty
    /// <c>JsonObject</c>, which differ, don't both equal an empty list, and an XML element isn't the list of its child
    /// nodes. <c>ShouldBeEquivalentTo</c> agrees.
    /// </summary>
    public static bool AreDifferentKindsOfValue(object expected, object actual)
    {
        if (expected is string != actual is string)
            return true;

        expected = CapturedSequence.Original(expected);
        actual = CapturedSequence.Original(actual);
        return JsonValues.IsJson(expected) != JsonValues.IsJson(actual) ||
               XmlValues.IsXml(expected) != XmlValues.IsXml(actual);
    }

    /// <summary>
    /// The step <see cref="For"/> takes once rules and JSON have had their say: what the two values are shaped as.
    /// </summary>
    public static EqualityStep Structural(object expected, object actual)
    {
        if (Unions.IsUnion(expected) || Unions.IsUnion(actual))
            return new(EqualityStepKind.Union);

        if (AreDifferentKindsOfValue(expected, actual))
            return new(EqualityStepKind.OwnEquality);

        if (expected is string && actual is string)
            return new(EqualityStepKind.String);

        if (Numbers.IsNumber(expected) && Numbers.IsNumber(actual))
            return new(EqualityStepKind.Number);

        // Anything it can enumerate, a Memory<T> included. Multidimensional arrays must match in rank and
        // dimension lengths instead of flattening, and the order an inherently unordered dictionary or set
        // enumerates in isn't part of its value (#1430).
        var expectedItems = SelfEnumerable.ItemsOf(expected) ?? ItemsOf(expected, actual);
        var actualItems = SelfEnumerable.ItemsOf(actual) ?? ItemsOf(actual, expected);
        if (expectedItems is not null && actualItems is not null)
        {
            if (!HaveSameArrayShape(expected, actual))
                return new(EqualityStepKind.ArrayShapeMismatch);

            var ignoresOrder = UnorderedCollection.IgnoresOrder(actual, expected);

            // A type that enumerates its own kind, such as a tree node enumerating its children, is compared by the
            // values themselves as well as by their items, so that two nodes with the same children but different
            // state don't pass as equal.
            if (!ignoresOrder && SelfEnumerable.EitherEnumeratesItsOwnKind(expected, actual))
                return new(
                    EqualityStepKind.SelfEnumerable,
                    expectedItems: expectedItems,
                    actualItems: actualItems);

            return new(
                ignoresOrder ? EqualityStepKind.UnorderedCollection : EqualityStepKind.Sequence,
                expectedItems: expectedItems,
                actualItems: actualItems);
        }

        // A key/value pair or a tuple is compared item by item, so a dictionary's entries compare like its values do
        // (#1408), and a tuple's items like the items on their own (#1429), not by the tuple's own Equals, which
        // compares a collection by reference.
        if (Tuples.AreComparedItemByItem(expected, actual))
            return new(EqualityStepKind.Tuple);

        return new(EqualityStepKind.OwnEquality);
    }

    /// <summary>
    /// The items of <paramref name="value"/> as it is compared with <paramref name="other"/>, or null when it isn't a
    /// sequence. Two dictionaries are compared by their entries, whatever else either enumerates (see
    /// <see cref="DictionaryEntries"/>). Against anything else, a dictionary is read as it enumerates itself.
    /// <c>ShouldBeEquivalentTo</c> agrees.
    /// </summary>
    public static IEnumerable? ItemsOf(object value, object other)
    {
        if (!value.TryGetEnumerable(out var items))
            return null;

        return UnorderedCollection.AreBothDictionaries(value, other) ? DictionaryEntries.Of(items) : items;
    }

    /// <summary>
    /// Whether <paramref name="value"/> could be compared with <paramref name="other"/> item by item: the other is a
    /// sequence too, and neither is a string.
    /// </summary>
    public static bool CanBeWalkedAgainst(object value, [NotNullWhen(true)] object? other) =>
        value is not string &&
        !NullEquivalence.IsNull(other) &&
        other.TryGetEnumerable(out _) &&
        !AreDifferentKindsOfValue(other, value);

    /// <summary>
    /// Whether two collections agree on multidimensional array shape. When neither is a multidimensional array
    /// (<see cref="Array.Rank"/> &gt; 1), any two sequences can be compared element by element; when either is,
    /// both must be arrays of the same rank and dimension lengths, matching <c>ShouldBeEquivalentTo</c>.
    /// </summary>
    public static bool HaveSameArrayShape(object expected, object actual)
    {
        var expectedArray = CapturedSequence.Original(expected) as Array;
        var actualArray = CapturedSequence.Original(actual) as Array;
        if (expectedArray is not { Rank: > 1 } && actualArray is not { Rank: > 1 })
            return true;

        if (expectedArray is null || actualArray is null || expectedArray.Rank != actualArray.Rank)
            return false;

        for (var dimension = 0; dimension < expectedArray.Rank; dimension++)
        {
            if (expectedArray.GetLength(dimension) != actualArray.GetLength(dimension))
                return false;
        }

        return true;
    }
}

/// <summary>
/// The steps of Shouldly's own rules, in the order it takes them.
/// </summary>
enum EqualityStepKind
{
    /// <summary>An equality rule registered with <see cref="ShouldlyConfiguration.UseEquality{T}(Func{T, T, bool})"/>.</summary>
    Rule,

    /// <summary>Two System.Text.Json values, compared as JSON.</summary>
    Json,

    /// <summary>At least one is a union, compared by what it holds.</summary>
    Union,

    /// <summary>Two strings, compared ordinally.</summary>
    String,

    /// <summary>Two numbers, compared by value whatever their types.</summary>
    Number,

    /// <summary>Two collections at least one of which is a dictionary or a set: items matched in any order.</summary>
    UnorderedCollection,

    /// <summary>
    /// A value whose type enumerates its own kind: its own equality and its items are both compared, so a tree node
    /// isn't equal to another by its children alone.
    /// </summary>
    SelfEnumerable,

    /// <summary>Two sequences: items compared in order.</summary>
    Sequence,

    /// <summary>A multidimensional array paired with an array of different rank/dimensions or a non-array.</summary>
    ArrayShapeMismatch,

    /// <summary>Two key/value pairs or tuples: items compared one by one.</summary>
    Tuple,

    /// <summary>
    /// The type's own equality: <c>IEquatable&lt;T&gt;</c>, an <c>Equals</c> override, <c>ValueType.Equals</c>, or
    /// reference equality.
    /// </summary>
    OwnEquality
}
