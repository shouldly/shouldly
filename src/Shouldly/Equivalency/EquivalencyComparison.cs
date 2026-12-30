using Shouldly.Internals;
using Shouldly.Internals.Failures;

namespace Shouldly.Equivalency;

/// <summary>
/// The equivalency engine: walks the actual/expected graphs with a per-node strategy
/// (leaf / dictionary / set / sequence / member-wise), selecting members from the type of
/// each expected value with subset semantics, and collects every difference instead of
/// stopping at the first. Two values that an equality rule covers (<see cref="EquivalencyOptions.UseEquality{T}(Func{T, T, bool})"/>,
/// then <see cref="EqualityRules"/>) are not walked: the rule decides.
/// </summary>
/// <remarks>
/// A value is compared by the shape of the type it is, not of the type its member or collection declares, so a
/// <c>Circle</c> in a <c>List&lt;Shape&gt;</c> is compared by a circle's members. The engine learns about types
/// only from the <see cref="IEquivalencyShapeProvider"/>, which it tells both types, so that a provider with a
/// closed set of shapes (a source-generated one) can stand in for the reflection provider: it resolves the types
/// it knows, and for a type it can't resolve the assertion throws, rather than comparing less.
/// </remarks>
internal sealed class EquivalencyComparison
{
    private readonly IEquivalencyShapeProvider _shapes;
    private readonly EquivalencyOptions _options;
    private readonly List<EquivalencyDifference> _differences = [];

    // The types, in the order first met, of values that differed member by member though their type's own equality
    // calls them equal (see ConsultOwnEquality). A failure names each once.
    private readonly List<Type> _equalByOwnEquality = [];

    // Pairs already compared. Made when first needed, as a trial that fails never does.
    private HashSet<VisitedPair>? _visitedPairs;

    // Pairs currently on the recursion stack (ancestors of the node being compared). Unlike
    // _visitedPairs (a per-comparison dedup cache that only grows), entries are pushed on the way
    // down and popped on the way back up, so this set always reflects the live ancestor chain.
    private readonly HashSet<VisitedPair> _activePairs;

    // Whether this only finds out if two items could be a pair (see IsEquivalent). It stops at the first difference,
    // and records only that there was one. A missing shape leaves the answer unknown, rather than stopping the
    // assertion, as another pairing may do without it.
    private readonly bool _isTrial;
    private bool _trialFailed;

    // Whether paths are kept. A trial has no difference to report, and matching n items can take n * n trials, so
    // it does without, unless it is there to say where a shape was missing (see IsEquivalent).
    private readonly bool _tracksPaths;
    private NotSupportedException? _missingShape;

    // The first shape missing from the trials of the matching in progress.
    private NotSupportedException? _missingShapeOfTrial;

    private EquivalencyComparison(IEquivalencyShapeProvider shapes, EquivalencyOptions options)
    {
        _shapes = shapes;
        _options = options;
        _activePairs = [];
        _tracksPaths = true;
    }

    private EquivalencyComparison(EquivalencyComparison parent, bool tracksPaths)
    {
        _shapes = parent._shapes;
        _options = parent._options;
        _activePairs = parent._activePairs;
        _isTrial = true;
        _tracksPaths = tracksPaths;
    }

    public static void Assert(
        object? actual,
        object? expected,
        EquivalencyOptions options,
        string? customMessage,
        string? actualExpression) =>
        Assert(actual, expected, options, customMessage, actualExpression, EquivalencyShapes.Current);

    /// <summary>Compares with the shapes of <paramref name="shapes"/>, rather than of the provider in use.</summary>
    internal static void Assert(
        object? actual,
        object? expected,
        EquivalencyOptions options,
        string? customMessage,
        string? actualExpression,
        IEquivalencyShapeProvider shapes)
    {
        var comparison = new EquivalencyComparison(shapes, options);
        comparison.CompareNodes(actual, expected, default, []);

        if (comparison._differences.Count == 0)
            return;

        throw Fail.ShouldBeEquivalentTo.With(comparison._differences, comparison._equalByOwnEquality)
            .For(actual, customMessage, actualExpression, inner: comparison.CollectMemberAccessException());
    }

    private Exception? CollectMemberAccessException()
    {
        List<Exception>? exceptions = null;
        foreach (var difference in _differences)
        {
            if (difference.Kind != EquivalencyDifferenceKind.MemberAccessFailed)
                continue;

            if (difference.ActualException is not null)
                (exceptions ??= []).Add(difference.ActualException);
            if (difference.ExpectedException is not null)
                (exceptions ??= []).Add(difference.ExpectedException);
        }

        return exceptions switch
        {
            null => null,
            [var single] => single,
            _ => new AggregateException(exceptions)
        };
    }

    private void CompareNodes(object? actual, object? expected, DeclaredTypes declared, List<string> path)
    {
        actual = NullEquivalence.Normalize(actual);
        expected = NullEquivalence.Normalize(expected);

        if (actual is null || expected is null)
        {
            // The path is deliberately left un-annotated with a type: with one side null there
            // is no single compared type to report.
            if (!(actual is null && expected is null))
                AddUnequal(path, expected, actual);

            return;
        }

        // An equality rule that covers both values decides, as it does in ShouldBe: whoever registered it has said
        // what makes two of them the same, so they are compared whole, as a leaf is, and never by their members
        // or items. This comes before the shape, so a type with a rule needs none. The rules given to this
        // comparison's options are asked first, then the registered ones. Two JSON values are judged the same way,
        // by the rule Shouldly has for them without being told.
        if (_options.Rules.TryDecide(expected, actual, out var ruleType, out var equalByRule) ||
            EqualityRules.TryDecide(expected, actual, out ruleType, out equalByRule))
        {
            if (!equalByRule)
            {
                AddDifference(
                    EquivalencyDifferenceKind.ValueMismatch,
                    AnnotateWithType(path, expected.GetType(), declared.Expected),
                    expected,
                    actual,
                    _isTrial || ruleType is null ? null : ExplanationWording.ByRule(ruleType));
            }

            return;
        }

        // An object is equivalent to itself, which needs no shape to know: a mock's type, made at run time, can't have
        // one. A boxed value is still compared, as whether two values share a box shouldn't change the outcome.
        if (ReferenceEquals(actual, expected) && actual is not ValueType)
            return;

        // The expected value's own type decides how the node is compared and which members are selected, so a
        // member or element declared as a base type or an interface is compared by all that the value has.
        if (!TryGetShape(expected, declared.Expected, path, out var shape))
            return;

        var annotatedPath = AnnotateWithType(path, shape.Type, declared.Expected);

        // Cycle guard for composite reference nodes. Leaves compare by value and cannot
        // form cycles; value types are copied and cannot participate in reference-identity cycles.
        // Tracking every composite kind here means a cycle that closes through a
        // collection, dictionary or set terminates instead of recursing until StackOverflow.
        var tracked = shape.Kind != EquivalencyNodeKind.Leaf && actual is not ValueType && expected is not ValueType;
        VisitedPair pair = default;
        if (tracked)
        {
            pair = new(actual, expected);

            // An in-progress ancestor pair reappearing is a cycle: treat it as equivalent (already
            // being compared). A pair already recorded in _visitedPairs was fully compared earlier in
            // this walk (a shared subgraph), so skip re-reporting the same differences.
            if (_activePairs.Contains(pair) || _visitedPairs?.Contains(pair) == true)
                return;

            _activePairs.Add(pair);
        }

        try
        {
            switch (shape.Kind)
            {
                case EquivalencyNodeKind.Leaf:
                    if (!LeafEquals(actual, expected))
                        AddUnequal(annotatedPath, expected, actual);
                    break;

                case EquivalencyNodeKind.Dictionary:
                case EquivalencyNodeKind.Set:
                case EquivalencyNodeKind.Sequence:
                    CompareCollections(actual, expected, shape, declared.Actual, annotatedPath);
                    if (!_trialFailed)
                        CompareMembers(actual, expected, shape, declared.Actual, annotatedPath);
                    break;

                case EquivalencyNodeKind.Opaque:
                    AddDifference(EquivalencyDifferenceKind.OpaqueType, annotatedPath, expected, actual, _isTrial ? null : TypeDisplayName.Full(TypeToName(shape.Type, declared.Expected)));
                    break;

                default:
                    CompareComplex(actual, expected, shape, declared.Actual, annotatedPath);
                    break;
            }
        }
        finally
        {
            if (tracked)
            {
                _activePairs.Remove(pair);
                if (!_trialFailed)
                    (_visitedPairs ??= []).Add(pair);
            }
        }
    }

    private void CompareComplex(object actual, object expected, EquivalencyTypeShape shape, Type? actualDeclaredType, List<string> path)
    {
        var before = new Mark(_differences.Count, _equalByOwnEquality.Count);

        // The type's own equality only changes what a failure says, so a trial doesn't ask it.
        var differingMembers = _isTrial ? null : new List<string>();
        if (!CompareMembers(actual, expected, shape, actualDeclaredType, path, differingMembers))
            AddDifference(EquivalencyDifferenceKind.VacuousComparison, path, expected, actual, _isTrial ? null : TypeDisplayName.Full(shape.Type));
        else if (differingMembers is { Count: > 0 })
            ConsultOwnEquality(actual, expected, shape, path, before, differingMembers);
    }

    /// <summary>
    /// Compares the members of <paramref name="shape"/>: every member of a complex type, or the members a
    /// collection type declares beyond its items. Returns whether any member was compared, rather than left out, and
    /// adds the name of each member that differed to <paramref name="differingMembers"/> when given.
    /// </summary>
    private bool CompareMembers(object actual, object expected, EquivalencyTypeShape shape, Type? actualDeclaredType, List<string> path, List<string>? differingMembers = null)
    {
        if (shape.Members.Count == 0)
            return false;

        var actualType = actual.GetType();
        var actualShape = shape;
        if (actualType != shape.Type && !TryGetShape(actual, actualDeclaredType, path, out actualShape))
            return true; // There are members to compare, even if they can't be.

        var comparedAny = false;
        foreach (var member in shape.Members)
        {
            if (_options.MembersToIgnore.Contains(member.Name) || IsLazyLoader(member))
                continue;

            comparedAny = true;

            var differencesBefore = _differences.Count;
            var memberPath = Append(path, member.Name);
            var actualMember = actualShape.FindMember(member.Name);
            if (actualMember is null)
            {
                AddDifference(EquivalencyDifferenceKind.MissingMember, memberPath, member.Name, actual, _isTrial ? null : TypeDisplayName.Full(actualType));
            }
            else
            {
                var actualRead = TryReadMember(actualMember, actual, out var actualValue, out var actualException);
                var expectedRead = TryReadMember(member, expected, out var expectedValue, out var expectedException);
                if (!actualRead || !expectedRead)
                {
                    AddDifference(
                        EquivalencyDifferenceKind.MemberAccessFailed,
                        memberPath,
                        expectedValue,
                        actualValue,
                        expectedException: expectedException,
                        actualException: actualException);
                }
                else
                {
                    CompareNodes(actualValue, expectedValue, new(actualMember.DeclaredType, member.DeclaredType), memberPath);
                }
            }

            if (_trialFailed)
                break;

            if (_differences.Count > differencesBefore)
                differingMembers?.Add(member.Name);
        }

        return comparedAny;
    }

    /// <summary>
    /// Whether a member holds EF Core's lazy loader (#1540). A lazy-loading proxy has a public one that its entity
    /// doesn't, and an entity can be given one in its constructor. It is a service that loads the entity's data and is
    /// none of it, with no members to compare, so without this neither two proxies nor a proxy and the entity it stands
    /// for could be equivalent. It is recognized by the full name of the type the member is declared as, which
    /// needs no reference to EF Core and is the same for a generated shape; not by the member's name, which
    /// an entity could use for data. A type with nothing else to compare still has nothing to compare.
    /// </summary>
    private static bool IsLazyLoader(EquivalencyMemberShape member) =>
        member.DeclaredType is { IsInterface: true, FullName: "Microsoft.EntityFrameworkCore.Infrastructure.ILazyLoader" };

    /// <summary>
    /// Compares the items of two collections: two dictionaries by key, and any other two in order, unless order
    /// isn't to be compared (see <see cref="OrderIsIgnored"/>).
    /// </summary>
    private void CompareCollections(object actual, object expected, EquivalencyTypeShape shape, Type? actualDeclaredType, List<string> path)
    {
        // A provider with a closed set of shapes may have none for the actual value. When that can be enumerated, it may
        // be a set or a dictionary, whose order isn't compared, so guessing could give the wrong answer.
        EquivalencyTypeShape? actualShape;
        if (actual is not IEnumerable or string)
            actualShape = _shapes.GetShape(actual.GetType(), actualDeclaredType);
        else if (!TryGetShape(actual, actualDeclaredType, path, out actualShape))
            return;

        // A string can be enumerated, and so can other values that are compared whole (a JsonArray), but none of
        // them is a collection: an empty string is not an empty dictionary.
        if (actual is string || actualShape?.Kind == EquivalencyNodeKind.Leaf)
        {
            AddUnequal(path, expected, actual);
            return;
        }

        if (shape.Kind == EquivalencyNodeKind.Dictionary && actualShape?.Kind == EquivalencyNodeKind.Dictionary)
        {
            if (_options.IgnoreOrder || OrderIsIgnored(shape, actualShape))
                CompareDictionaries(actual, expected, shape, actualShape, path);
            else
                CompareOrderedDictionaries(actual, expected, shape, actualShape, path);
            return;
        }

        var elementTypes = new DeclaredTypes(actualShape?.ElementType, shape.ElementType);
        if (expected is Array { Rank: > 1 } || actual is Array { Rank: > 1 })
            CompareMultidimensionalArrays(actual, expected, elementTypes, path);
        else if (_options.IgnoreOrder || OrderIsIgnored(shape, actualShape))
            CompareUnordered(actual, expected, shape, actualShape, elementTypes, path);
        else
            CompareSequences(actual, expected, shape, actualShape, elementTypes, path);
    }

    /// <summary>
    /// Whether two collections are compared without regard to order, as <c>ShouldBe</c> decides it (see
    /// <see cref="UnorderedCollection"/>): at least one side is an inherently unordered dictionary or set
    /// (<c>!KeepsAnOrder</c>). A <c>HashSet&lt;T&gt;</c> or <c>Dictionary&lt;K, V&gt;</c> has no order to compare.
    /// A <c>SortedSet&lt;T&gt;</c> or <c>OrderedDictionary&lt;K, V&gt;</c> does, so two ordered collections (or an
    /// ordered collection and a list) are compared in order.
    /// </summary>
    private static bool OrderIsIgnored(EquivalencyTypeShape expected, EquivalencyTypeShape? actual) =>
        IsInherentlyUnordered(expected) || (actual is not null && IsInherentlyUnordered(actual));

    private static bool IsInherentlyUnordered(EquivalencyTypeShape shape) =>
        shape.Kind is EquivalencyNodeKind.Dictionary or EquivalencyNodeKind.Set && !shape.KeepsAnOrder;

    private void CompareSequences(object actual, object expected, EquivalencyTypeShape shape, EquivalencyTypeShape? actualShape, DeclaredTypes elementType, List<string> path)
    {
        if (!TryGetActualElements(actual, actualShape, out var actualElements))
        {
            AddUnequal(path, expected, actual);
            return;
        }

        var expectedList = shape.GetElements(expected).Cast<object?>().ToList();
        var actualList = actualElements.Cast<object?>().ToList();

        if (actualList.Count != expectedList.Count)
        {
            AddDifference(EquivalencyDifferenceKind.ValueMismatch, Append(path, "Count"), expectedList.Count, actualList.Count);
            return;
        }

        for (var i = 0; i < actualList.Count && !_trialFailed; i++)
            CompareNodes(actualList[i], expectedList[i], elementType, AppendElement(path, i));
    }

    private void CompareMultidimensionalArrays(object actual, object expected, DeclaredTypes elementType, List<string> path)
    {
        if (expected is not Array expectedArray || actual is not Array actualArray || actualArray.Rank != expectedArray.Rank)
        {
            AddDifference(EquivalencyDifferenceKind.ValueMismatch, path, expected, actual);
            return;
        }

        for (var dimension = 0; dimension < expectedArray.Rank; dimension++)
        {
            if (actualArray.GetLength(dimension) != expectedArray.GetLength(dimension))
            {
                AddDifference(
                    EquivalencyDifferenceKind.ValueMismatch,
                    Append(path, $"GetLength({dimension})"),
                    expectedArray.GetLength(dimension),
                    actualArray.GetLength(dimension));
                return;
            }
        }

        var indices = new int[expectedArray.Rank];
        var expectedFlat = expectedArray.Cast<object?>().ToList();
        var actualFlat = actualArray.Cast<object?>().ToList();
        for (var i = 0; i < expectedFlat.Count && !_trialFailed; i++)
        {
            CompareNodes(actualFlat[i], expectedFlat[i], elementType, _tracksPaths ? Append(path, $"Element [{string.Join(",", indices)}]") : path);

            for (var dimension = expectedArray.Rank - 1; dimension >= 0; dimension--)
            {
                if (++indices[dimension] < expectedArray.GetLength(dimension))
                    break;

                indices[dimension] = 0;
            }
        }
    }

    private void CompareUnordered(object actual, object expected, EquivalencyTypeShape shape, EquivalencyTypeShape? actualShape, DeclaredTypes elementType, List<string> path)
    {
        if (!TryGetActualElements(actual, actualShape, out var actualElements))
        {
            AddUnequal(path, expected, actual);
            return;
        }

        var expectedList = shape.GetElements(expected).Cast<object?>().ToList();
        var actualList = actualElements.Cast<object?>().ToList();

        if (actualList.Count != expectedList.Count)
        {
            AddDifference(EquivalencyDifferenceKind.ValueMismatch, Append(path, "Count"), expectedList.Count, actualList.Count);
            return;
        }

        // Pair expected elements to distinct equivalent actual elements with maximum bipartite
        // matching, so a complete pairing is found whenever one exists. A greedy first-match can
        // otherwise orphan an expected element whose only equivalent partner was already claimed.
        var matchOfExpected = MatchByEquivalence(
            expectedList.Count,
            actualList.Count,
            (e, a) => IsEquivalent(actualList[a], expectedList[e], elementType));
        if (matchOfExpected is null)
            return;

        for (var i = 0; i < expectedList.Count; i++)
        {
            if (matchOfExpected[i] < 0)
                AddDifference(EquivalencyDifferenceKind.MissingElement, path, expectedList[i], actual);
        }
    }

    private static bool TryGetActualElements(object actual, EquivalencyTypeShape? actualShape, [NotNullWhen(true)] out IEnumerable? elements)
    {
        if (actualShape is { Kind: EquivalencyNodeKind.Sequence or EquivalencyNodeKind.Set or EquivalencyNodeKind.Dictionary })
        {
            elements = actualShape.GetElements(actual);
            return true;
        }

        // A Memory<T> that a closed shape provider has no shape for can only be a sequence.
        if (actualShape is null && actual.TryGetEnumerable(out elements))
            return true;

        elements = null;
        return false;
    }

    private void CompareOrderedDictionaries(object actual, object expected, EquivalencyTypeShape shape, EquivalencyTypeShape actualShape, List<string> path)
    {
        var expectedEntries = shape.GetEntries(expected).ToList();
        var actualEntries = actualShape.GetEntries(actual).ToList();

        if (actualEntries.Count != expectedEntries.Count)
        {
            AddDifference(EquivalencyDifferenceKind.ValueMismatch, Append(path, "Count"), expectedEntries.Count, actualEntries.Count);
            return;
        }

        var keyTypes = new DeclaredTypes(actualShape.KeyType, shape.KeyType);
        var valueTypes = new DeclaredTypes(actualShape.ValueType, shape.ValueType);
        for (var i = 0; i < expectedEntries.Count && !_trialFailed; i++)
        {
            var entryPath = AppendElement(path, i);
            CompareNodes(actualEntries[i].Key, expectedEntries[i].Key, keyTypes, Append(entryPath, "Key"));
            if (!_trialFailed)
                CompareNodes(actualEntries[i].Value, expectedEntries[i].Value, valueTypes, Append(entryPath, "Value"));
        }
    }

    private void CompareDictionaries(object actual, object expected, EquivalencyTypeShape shape, EquivalencyTypeShape actualShape, List<string> path)
    {
        var expectedEntries = shape.GetEntries(expected).ToList();
        var actualEntries = actualShape.GetEntries(actual).ToList();

        if (_isTrial && actualEntries.Count != expectedEntries.Count)
        {
            _trialFailed = true;
            return;
        }

        // Match keys with maximum bipartite matching (see CompareUnordered) so that, when a key is
        // equivalent to more than one candidate (complex keys, or floating-point keys within
        // DefaultFloatingPointTolerance of each other), a greedy pairing cannot wrongly leave a
        // matchable key unmatched. Entries whose values also match are paired first, so an ambiguous
        // key isn't paired with the wrong entry and its value reported as a mismatch; the leftovers are
        // then paired by key alone, so a genuine value mismatch is still reported against its key.
        var keyTypes = new DeclaredTypes(actualShape.KeyType, shape.KeyType);
        var valueTypes = new DeclaredTypes(actualShape.ValueType, shape.ValueType);
        bool? KeysMatch(int e, int a) => IsEquivalent(actualEntries[a].Key, expectedEntries[e].Key, keyTypes);

        // Values that differ rule out a pair even when its keys can't be compared: null & false is false.
        bool? EntriesMatch(int e, int a)
        {
            var keysMatch = KeysMatch(e, a);
            return keysMatch == false ? false : keysMatch & IsEquivalent(actualEntries[a].Value, expectedEntries[e].Value, valueTypes);
        }

        var matchOfExpected = MatchByEquivalence(
            expectedEntries.Count,
            actualEntries.Count,
            EntriesMatch);
        if (matchOfExpected is null)
            return;

        // Whole entries were matched, so the dictionaries are equivalent when each has a partner. What follows only
        // finds out what to say of those that don't.
        if (_isTrial)
        {
            _trialFailed = matchOfExpected.Contains(-1);
            return;
        }

        var matchedActual = new bool[actualEntries.Count];
        foreach (var matchIndex in matchOfExpected)
        {
            if (matchIndex >= 0)
                matchedActual[matchIndex] = true;
        }

        var unmatchedExpected = Enumerable.Range(0, expectedEntries.Count).Where(e => matchOfExpected[e] < 0).ToList();
        if (unmatchedExpected.Count > 0)
        {
            var unmatchedActual = Enumerable.Range(0, actualEntries.Count).Where(a => !matchedActual[a]).ToList();

            // The dictionaries are known to differ by now, so keys that can't be compared are only left unpaired, and
            // never make this null.
            var keyOnlyMatch = MatchByEquivalence(
                unmatchedExpected.Count,
                unmatchedActual.Count,
                (e, a) => KeysMatch(unmatchedExpected[e], unmatchedActual[a]) == true)!;

            for (var i = 0; i < unmatchedExpected.Count; i++)
            {
                if (keyOnlyMatch[i] >= 0)
                    matchOfExpected[unmatchedExpected[i]] = unmatchedActual[keyOnlyMatch[i]];
            }
        }

        for (var i = 0; i < expectedEntries.Count; i++)
        {
            var matchIndex = matchOfExpected[i];
            if (matchIndex < 0)
            {
                AddDifference(EquivalencyDifferenceKind.MissingKey, path, expectedEntries[i].Key, actual);
                continue;
            }

            matchedActual[matchIndex] = true;
            CompareNodes(actualEntries[matchIndex].Value, expectedEntries[i].Value, valueTypes, Append(path, $"[{expectedEntries[i].Key.ToStringAwesomely()}]"));
        }

        var unexpectedKeys = new List<object?>();
        for (var j = 0; j < actualEntries.Count; j++)
        {
            if (!matchedActual[j])
                unexpectedKeys.Add(actualEntries[j].Key);
        }

        if (unexpectedKeys.Count > 0)
            AddDifference(EquivalencyDifferenceKind.UnexpectedKeys, path, expected, unexpectedKeys);
    }

    /// <summary>
    /// Whether two items could be a pair, for order-insensitive matching. Null when no difference was found but a
    /// shape was missing, so there may be one.
    /// </summary>
    private bool? IsEquivalent(object? actual, object? expected, DeclaredTypes declared)
    {
        var trial = Try(actual, expected, declared, _isTrial && _tracksPaths);
        if (trial._trialFailed)
            return false;

        if (trial._missingShape is null)
            return true;

        if (_missingShapeOfTrial is null)
        {
            _missingShapeOfTrial = trial._missingShape;

            // The assertion may have to throw this, so it compares the two again, to say where the shape was missing.
            if (!_isTrial)
                _missingShapeOfTrial = Try(actual, expected, declared, tracksPaths: true)._missingShape ?? _missingShapeOfTrial;
        }

        return null;
    }

    private EquivalencyComparison Try(object? actual, object? expected, DeclaredTypes declared, bool tracksPaths)
    {
        // Share the live ancestor set. Entries are pushed and popped in CompareNodes, so the set is restored
        // when this returns and sibling trials never observe each other's entries. The sub-comparison
        // still gets a fresh _visitedPairs, keeping each trial's shared-subgraph dedup independent - a
        // pair fully compared in one trial must be re-derived in another rather than assumed equal.
        var trial = new EquivalencyComparison(this, tracksPaths);
        trial.CompareNodes(actual, expected, declared, []);
        return trial;
    }

    /// <summary>
    /// Matches expected with actual elements by <paramref name="equivalent"/>, which gives null for two that can't be
    /// compared for want of a shape. Those are left unpaired. That is right when every element finds a partner without
    /// them, and also when some element, on either side, would have none even if they were all equivalent. Otherwise the result depends
    /// on the missing shape, so the assertion throws, or, in a trial, this returns null.
    /// </summary>
    private int[]? MatchByEquivalence(int expectedCount, int actualCount, Func<int, int, bool?> equivalent)
    {
        // Equivalence results are memoized, so no element pair is ever compared twice.
        var cache = new Dictionary<long, bool?>();
        bool? Compare(int expectedIndex, int actualIndex)
        {
            var key = (long)expectedIndex * actualCount + actualIndex;
            if (!cache.TryGetValue(key, out var result))
            {
                result = equivalent(expectedIndex, actualIndex);
                cache[key] = result;
            }

            return result;
        }

        _missingShapeOfTrial = null;
        var matchOfExpected = MaximumMatching(expectedCount, actualCount, (e, a) => Compare(e, a) == true);
        if (_missingShapeOfTrial is null ||
            !matchOfExpected.Contains(-1) ||
            expectedCount != actualCount ||
            MaximumMatching(expectedCount, actualCount, (e, a) => Compare(e, a) != false).Contains(-1))
        {
            return matchOfExpected;
        }

        StopForMissingShape(_missingShapeOfTrial);
        return null;
    }

    /// <summary>
    /// Maximum bipartite matching between expected and actual elements, where
    /// <paramref name="canMatch"/>(e, a) reports whether expected element e can be paired with
    /// actual element a. Returns an array indexed by expected element giving its matched actual
    /// index, or -1 when it cannot be matched.
    ///
    /// A greedy first pass resolves the common case (everything matches, or a genuine mismatch)
    /// without a full N*N equivalence matrix; only the expected elements it leaves unmatched fall
    /// back to augmenting-path search, which can reshuffle earlier assignments to free a partner.
    /// This keeps the order-insensitive path close to greedy cost on normal inputs while still finding
    /// a complete matching whenever one exists.
    /// </summary>
    private static int[] MaximumMatching(int expectedCount, int actualCount, Func<int, int, bool> canMatch)
    {
        var matchOfActual = new int[actualCount];
        for (var actualIndex = 0; actualIndex < actualCount; actualIndex++)
            matchOfActual[actualIndex] = -1;

        // Greedy warm-start: each expected element claims the first still-free equivalent actual.
        List<int>? unmatchedGreedily = null;
        for (var expectedIndex = 0; expectedIndex < expectedCount; expectedIndex++)
        {
            var matched = false;
            for (var actualIndex = 0; actualIndex < actualCount; actualIndex++)
            {
                if (matchOfActual[actualIndex] < 0 && canMatch(expectedIndex, actualIndex))
                {
                    matchOfActual[actualIndex] = expectedIndex;
                    matched = true;
                    break;
                }
            }

            if (!matched)
                (unmatchedGreedily ??= []).Add(expectedIndex);
        }

        // Only the greedy leftovers can start an augmenting path; already-matched elements stay
        // matched, so attempting to augment them would never improve the matching.
        if (unmatchedGreedily != null)
        {
            foreach (var expectedIndex in unmatchedGreedily)
                Augment(expectedIndex, matchOfActual, canMatch, actualCount, new bool[actualCount]);
        }

        var matchOfExpected = new int[expectedCount];
        for (var expectedIndex = 0; expectedIndex < expectedCount; expectedIndex++)
            matchOfExpected[expectedIndex] = -1;

        for (var actualIndex = 0; actualIndex < actualCount; actualIndex++)
        {
            if (matchOfActual[actualIndex] >= 0)
                matchOfExpected[matchOfActual[actualIndex]] = actualIndex;
        }

        return matchOfExpected;

        static bool Augment(int expectedIndex, int[] matchOfActual, Func<int, int, bool> canMatch, int actualCount, bool[] seen)
        {
            for (var actualIndex = 0; actualIndex < actualCount; actualIndex++)
            {
                if (seen[actualIndex] || !canMatch(expectedIndex, actualIndex))
                    continue;

                seen[actualIndex] = true;
                if (matchOfActual[actualIndex] < 0 || Augment(matchOfActual[actualIndex], matchOfActual, canMatch, actualCount, seen))
                {
                    matchOfActual[actualIndex] = expectedIndex;
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Asks the type's own equality about two values that differ member by member, once the members have decided.
    /// It never changes the outcome, only what the failure says:
    /// <list type="bullet">
    /// <item>When it calls the values equal (an entity equal by Id, a value whose Equals ignores case), the failure
    /// names the type, so the reader knows why <c>ShouldBe</c> would pass and how to compare the type that way.</item>
    /// <item>When it agrees they differ, and the differences span several members, they are reported as one: the two
    /// values as their type writes them, and the members that differ. A NodaTime <c>LocalDate</c> is one difference
    /// of dates, not three of <c>Day</c>, <c>DayOfWeek</c> and <c>DayOfYear</c>. A record's equality is its
    /// members, which say more than the record does as a whole, so a record is left as it is, and so is a value with a
    /// member that had nothing to compare: the guard's guidance would be lost, and the member named as differing when
    /// it may not.</item>
    /// </list>
    /// Folding drops what the members' comparison recorded, notes included: a note names values the failure shows.
    /// </summary>
    private void ConsultOwnEquality(
        object actual,
        object expected,
        EquivalencyTypeShape shape,
        List<string> path,
        Mark before,
        List<string> differingMembers)
    {
        // An anonymous type's Equals compares its members as ShouldBe would, and it has no name to register a rule by.
        if (!shape.DefinesEquality || TypeInspection.IsAnonymous(shape.Type))
            return;

        bool equal;
        try
        {
            equal = Equality<object?>.Default.Equal(actual, expected);
        }
        catch (Exception)
        {
            // An Equals that throws says nothing either way.
            return;
        }

        if (equal)
        {
            if (!_equalByOwnEquality.Contains(shape.Type))
                _equalByOwnEquality.Add(shape.Type);
        }
        else if (differingMembers.Count > 1 && !shape.IsRecord && !HasUncomparableMember(before) && ReadsAsAValue(actual, expected))
        {
            _differences.RemoveRange(before.Differences, _differences.Count - before.Differences);
            _equalByOwnEquality.RemoveRange(before.Notes, _equalByOwnEquality.Count - before.Notes);
            AddDifference(EquivalencyDifferenceKind.ValueMismatch, path, expected, actual, DifferAt(differingMembers));
        }
    }

    /// <summary>How much had been recorded before a node's members were compared.</summary>
    private readonly record struct Mark(int Differences, int Notes);

    private static bool TryReadMember(EquivalencyMemberShape member, object instance, out object? value, out Exception? exception)
    {
        try
        {
            value = member.GetValue(instance);
            exception = null;
            return true;
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            value = null;
            exception = ex.InnerException;
            return false;
        }
        catch (Exception ex)
        {
            value = null;
            exception = ex;
            return false;
        }
    }

    private bool HasUncomparableMember(Mark before)
    {
        for (var i = before.Differences; i < _differences.Count; i++)
        {
            if (_differences[i].Kind is EquivalencyDifferenceKind.VacuousComparison or EquivalencyDifferenceKind.OpaqueType or EquivalencyDifferenceKind.MemberAccessFailed)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Whether a failure can show the two values whole: they are of one type, which writes them as text of its own,
    /// different for each. Values of different types differ in which members they have, which only the members show;
    /// and a type without a <c>ToString</c> of its own reads as its name.
    /// </summary>
    private static bool ReadsAsAValue(object actual, object expected)
    {
        if (actual.GetType() != expected.GetType())
            return false;

        try
        {
            var expectedText = expected.ToString();
            return expectedText != expected.GetType().ToString() &&
                   expected.ToStringAwesomely() != actual.ToStringAwesomely();
        }
        catch (Exception)
        {
            return false;
        }
    }

    private const int DifferingMembersNamed = 5;

    private static string DifferAt(List<string> members)
    {
        var named = string.Join(", ", members.Take(DifferingMembersNamed));
        var others = members.Count - DifferingMembersNamed;
        return others > 0
            ? $"they differ at {named} and {others} other members"
            : $"they differ at {named}";
    }

    private static bool LeafEquals(object actual, object expected)
    {
        if (ReferenceEquals(actual, expected))
            return true;

        // Two numbers are compared as ShouldBe compares them, whatever their types (see Numbers).
        if (Numbers.IsNumber(actual) && Numbers.IsNumber(expected))
            return Numbers.Equal(expected, actual);

        // Leaves are compared as single values (never walked as sequences, e.g. string vs char[] or
        // JsonArray vs List<JsonNode>), using the same OwnEquality chain as ShouldBe (most-derived runtime
        // IEquatable<U>, then object.Equals), called on expected (#1076).
        return Internals.EqualityComparer<object?>.OwnEquality(expected, actual);
    }

    /// <summary>
    /// The shape of <paramref name="value"/>'s own type. A provider that knows a closed set of types can't always
    /// give one, and then the comparison stops: carrying on with the shape of the declared type would compare
    /// fewer members than the value has, and pass when they differ. Only in a trial does this return false.
    /// </summary>
    private bool TryGetShape(object value, Type? declaredType, List<string> path, [NotNullWhen(true)] out EquivalencyTypeShape? shape)
    {
        shape = _shapes.GetShape(value.GetType(), declaredType);
        if (shape is not null)
            return true;

        StopForMissingShape(EquivalencyShapes.NoShapeFor(
            value.GetType(),
            path.Count == 0 ? "" : $" (at {string.Join(" > ", path).Trim()})"));
        return false;
    }

    private void StopForMissingShape(NotSupportedException missingShape)
    {
        if (!_isTrial)
            throw missingShape;

        _missingShape ??= missingShape;
    }

    /// <summary>Adds a difference between two values compared whole, and explains it when their text doesn't.</summary>
    private void AddUnequal(List<string> path, object? expected, object? actual) =>
        AddDifference(EquivalencyDifferenceKind.ValueMismatch, path, expected, actual, _isTrial ? null : ExplanationWording.ExplainLeafOrNull(actual, expected));

    private void AddDifference(
        EquivalencyDifferenceKind kind,
        List<string> path,
        object? expected,
        object? actual,
        string? detail = null,
        Exception? expectedException = null,
        Exception? actualException = null)
    {
        if (_isTrial)
            _trialFailed = true;
        else
            _differences.Add(new(kind, path, expected, actual, detail, expectedException, actualException));
    }

    /// <summary>
    /// The type a path names a node by: the type it was compared as, unless that is one of .NET's own internal
    /// types (<c>RuntimeType</c>, a LINQ iterator), which the type it is declared as says more plainly.
    /// </summary>
    private static Type TypeToName(Type comparedType, Type? declaredType) =>
        declaredType is not null &&
        declaredType != typeof(object) &&
        !comparedType.IsVisible &&
        comparedType.Namespace is { } @namespace &&
        (@namespace == "System" || @namespace.StartsWith("System.", StringComparison.Ordinal))
            ? declaredType
            : comparedType;

    private List<string> AnnotateWithType(List<string> path, Type comparedType, Type? declaredType)
    {
        if (!_tracksPaths)
            return path;

        var annotated = new List<string>(path);
        var typeName = $" [{TypeDisplayName.Full(TypeToName(comparedType, declaredType))}]";
        if (annotated.Count == 0)
            annotated.Add(typeName);
        else
            annotated[annotated.Count - 1] += typeName;

        return annotated;
    }

    private List<string> Append(List<string> path, string segment) =>
        _tracksPaths ? [.. path, segment] : path;

    private List<string> AppendElement(List<string> path, int index) =>
        _tracksPaths ? Append(path, $"Element [{index}]") : path;

    /// <summary>
    /// The types the members or collections holding the two values declare them as, when known. They don't decide
    /// how a value is compared. They are passed to the shape provider, which may need them for a value whose own
    /// type it has no shape for, such as a LINQ iterator held as an <c>IEnumerable&lt;T&gt;</c>.
    /// </summary>
    private readonly struct DeclaredTypes(Type? actual, Type? expected)
    {
        public Type? Actual { get; } = actual;

        public Type? Expected { get; } = expected;
    }

    private readonly struct VisitedPair : IEquatable<VisitedPair>
    {
        private readonly object _actual;
        private readonly object _expected;

        public VisitedPair(object actual, object expected)
        {
            _actual = actual;
            _expected = expected;
        }

        public bool Equals(VisitedPair other) =>
            ReferenceEquals(_actual, other._actual) && ReferenceEquals(_expected, other._expected);

        public override bool Equals(object? obj) =>
            obj is VisitedPair other && Equals(other);

        public override int GetHashCode() =>
            (RuntimeHelpers.GetHashCode(_actual) * 397) ^ RuntimeHelpers.GetHashCode(_expected);
    }
}
