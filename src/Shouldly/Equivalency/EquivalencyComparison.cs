using System.Collections.Specialized;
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
/// it knows, and for a type it can't resolve the assertion throws, rather than comparing less. The one value not
/// compared as the type it is, is a proxy made at run time (see <see cref="ProxiedType"/>).
/// </remarks>
internal sealed class EquivalencyComparison
{
    private readonly IEquivalencyShapeProvider _shapes;
    private readonly EquivalencyOptions _options;
    private readonly List<EquivalencyDifference> _differences = [];

    // The types of values that differed member by member though their type's own equality calls them equal (see
    // ConsultOwnEquality): one for each value, with the index of the first of its differences. A failure names each type
    // once, if it shows that difference of any of its values.
    private readonly List<(Type Type, int FirstDifference)> _equalByOwnEquality = [];

    // Pairs already compared. Made when first needed, as a trial that fails never does.
    private HashSet<VisitedPair>? _visitedPairs;

    // Pairs currently on the recursion stack (ancestors of the node being compared). Unlike
    // _visitedPairs (a per-comparison dedup cache that only grows), entries are pushed on the way
    // down and popped on the way back up, so this set always reflects the live ancestor chain.
    private readonly HashSet<VisitedPair> _activePairs;

    // The same two for value types (see IsRepeatedValue): the pairs being compared, outermost first, and those met as
    // members of a value inside another value of their own type.
    private readonly List<VisitedPair> _activeValues;
    private List<VisitedPair>? _visitedValues;

    // How many of the latest pairs a value is looked for in, so that values that nest without end and never repeat
    // reach the end of the stack in good time. A cycle of up to this many values is found.
    private const int RepeatedValueWindow = 1000;

    // For the methods that recurse at each level of a graph. A test compares a deep graph once, so they would otherwise
    // run as the JIT first compiles them, with frames twice the size, and get half as deep. This is
    // MethodImplOptions.AggressiveOptimization, which netstandard2.0 doesn't name; .NET Framework ignores it.
    private const MethodImplOptions SmallFrames = (MethodImplOptions)512;

    // Whether this only finds out if two items could be a pair (see IsEquivalent). It stops at the first difference,
    // and records only that there was one. A missing shape leaves the answer unknown, rather than stopping the
    // assertion, as another pairing may do without it.
    private readonly bool _isTrial;
    private bool _trialFailed;

    // Whether paths are kept. A trial has no difference to report, and matching n items can take n * n trials, so
    // it does without, unless it is there to say where a shape was missing or the stack ran out (see IsEquivalent).
    private readonly bool _tracksPaths;

    // Where the values being compared are in the paths to ignore, or null where no path leads. Items, and the keys and
    // values of a dictionary, are where their collection is.
    private IgnoredPaths? _ignored;

    // Whether two values couldn't be compared for want of a shape.
    private bool _lacksShape;

    // The shapes found to be missing, for this and its trials. Once one is needed, the comparison only goes on to find
    // the others, so that the assertion can name them all.
    private readonly MissingShapes _missing;

    // Whether the stack ran out before the end (see AddStop).
    private bool _wasStopped;

    // Whether that was so in any trial of the matching in progress.
    private bool _trialLackedShape;

    private EquivalencyComparison(IEquivalencyShapeProvider shapes, EquivalencyOptions options)
    {
        _shapes = shapes;
        _options = options;
        _activePairs = [];
        _activeValues = [];
        _missing = new();
        _tracksPaths = true;
        _ignored = IgnoredPaths.From(options.MembersToIgnore);
    }

    private EquivalencyComparison(EquivalencyComparison parent, bool tracksPaths)
    {
        _shapes = parent._shapes;
        _options = parent._options;
        _activePairs = parent._activePairs;
        _activeValues = parent._activeValues;
        _missing = parent._missing;
        _ignored = parent._ignored;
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
        try
        {
            comparison.CompareNodes(actual, expected, default, EquivalencyPath.Root.StepToItself());
        }
        catch (Exception) when (comparison._missing.Needed.Count > 0)
        {
            // It had only gone on to find other missing shapes.
        }
        catch (NestedTooDeeplyException stopped)
        {
            comparison.AddStop(stopped);

            // Without its expression, the failure names the actual value by writing it out, which may not end either.
            actual = actual?.GetType();
        }

        if (comparison._missing.Needed.Count > 0)
            throw comparison._missing.ToException();

        if (comparison._differences.Count == 0)
            return;

        // Everything a failure carries is of the differences it shows: the notes name values that it shows, and a runner
        // that writes out the inner exceptions would otherwise go past the limit.
        var shown = comparison._differences;
        if (!comparison._wasStopped)
            shown = [.. shown.Take(ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages)];

        var equalByOwnEquality = comparison._equalByOwnEquality
            .Where(note => note.FirstDifference < shown.Count)
            .Select(note => note.Type)
            .Distinct()
            .ToList();

        throw Fail.ShouldBeEquivalentTo.With(shown, comparison._differences.Count, equalByOwnEquality)
            .For(actual, customMessage, actualExpression, inner: CollectMemberAccessException(shown));
    }

    private static Exception? CollectMemberAccessException(List<EquivalencyDifference> shown)
    {
        List<Exception>? exceptions = null;
        foreach (var difference in shown)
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

    [MethodImpl(SmallFrames)]
    private void CompareNodes(object? actual, object? expected, in DeclaredTypes declared, in EquivalencyStep step)
    {
        actual = NullEquivalence.Normalize(actual);
        expected = NullEquivalence.Normalize(expected);

        if (actual is null || expected is null)
        {
            // The path is deliberately left un-annotated with a type: with one side null there
            // is no single compared type to report.
            if (!(actual is null && expected is null))
                AddUnequal(PathTo(step), expected, actual);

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
                    PathTo(step, ProxiedType.Of(expected.GetType()), declared.Expected),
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

        if (TryCompareContents(actual, expected, declared, step))
            return;

        // The expected value's own type decides how the node is compared and which members are selected, so a
        // member or element declared as a base type or an interface is compared by all that the value has.
        if (!TryGetShape(expected, declared.Expected, step, out var shape))
            return;

        // Most nodes are leaves, and most leaves are equal, so a leaf has no path made for it until it differs.
        if (shape.Kind == EquivalencyNodeKind.Leaf)
        {
            if (!LeafEquals(actual, expected))
                AddUnequal(PathTo(step, shape.Type, declared.Expected), expected, actual);

            return;
        }

        var path = PathTo(step, shape.Type, declared.Expected);

        // Cycle guard for reference nodes. Value types are copied and cannot participate in reference-identity cycles.
        // Tracking every composite kind here means a cycle that closes through a
        // collection, dictionary or set terminates instead of recursing until StackOverflow.
        var tracked = actual is not ValueType && expected is not ValueType;
        VisitedPair pair = default;
        if (tracked)
        {
            pair = new(actual, expected, _ignored);

            // An in-progress ancestor pair reappearing is a cycle: treat it as equivalent (already
            // being compared). A pair already recorded in _visitedPairs was fully compared earlier in
            // this walk (a shared subgraph), so skip re-reporting the same differences.
            if (_activePairs.Contains(pair) || _visitedPairs?.Contains(pair) == true)
                return;

            _activePairs.Add(pair);
        }

        var isValue = actual is ValueType && expected is ValueType;
        if (isValue)
        {
            pair = new(actual, expected, _ignored);
            if (IsRepeatedValue(pair, declared.ByAValue))
                return;

            _activeValues.Add(pair);
        }

        try
        {
            // Unwinding to Assert before the failure is put into words gives it the whole stack to do so. It also ends
            // the comparison: going on with the other members would run out of stack again in each, at every level.
            if (!HasSufficientStack())
                throw new NestedTooDeeplyException(path, TypeToName(shape.Type, declared.Expected));

            switch (shape.Kind)
            {
                case EquivalencyNodeKind.Dictionary:
                case EquivalencyNodeKind.Set:
                case EquivalencyNodeKind.Sequence:
                    CompareCollections(actual, expected, shape, declared.Actual, path);
                    if (!_trialFailed)
                        CompareMembers(actual, expected, shape, declared.Actual, path, out _);
                    break;

                case EquivalencyNodeKind.Opaque:
                    AddDifference(EquivalencyDifferenceKind.OpaqueType, path, expected, actual, _isTrial ? null : TypeDisplayName.Full(TypeToName(shape.Type, declared.Expected)));
                    break;

                default:
                    CompareComplex(actual, expected, shape, declared.Actual, path);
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

            if (isValue)
                _activeValues.RemoveAt(_activeValues.Count - 1);
        }
    }

    /// <summary>Compares what two values hold, when either is a union.</summary>
    [MethodImpl(SmallFrames)]
    private bool TryCompareContents(object actual, object expected, in DeclaredTypes declared, in EquivalencyStep step)
    {
        var actualIsUnion = Unions.TryGetContents(actual, out var actualContents);
        var expectedIsUnion = Unions.TryGetContents(expected, out var expectedContents);
        if (!actualIsUnion && !expectedIsUnion)
            return false;

        // A union that is a class can hold itself.
        if (!HasSufficientStack())
            throw new NestedTooDeeplyException(PathTo(step), expected.GetType());

        // The declared type is the union's, which says nothing of what it holds.
        CompareNodes(
            actualIsUnion ? actualContents : actual,
            expectedIsUnion ? expectedContents : expected,
            new(actualIsUnion ? null : declared.Actual, expectedIsUnion ? null : declared.Expected, declared.ByAValue),
            step);
        return true;
    }

    /// <summary>
    /// The cycle guard for value types. A value can't hold itself, but a computed member can return one of its own
    /// type (a vector's <c>Normalized</c>), or a view of the value it came from (the <c>Token</c> of a Roslyn token's
    /// trivia), each time as a new copy. So values are told apart by their bits, as references are by identity: two
    /// with the same bits have the same state, whereas their own <c>Equals</c> could ignore some of it.
    /// </summary>
    /// <remarks>
    /// Only a value inside another of its own type is ever skipped. One that is the same on both sides is skipped
    /// without its members being read, as an object compared with itself is, so a getter that throws isn't reported.
    /// </remarks>
    /// <param name="pair">The two values.</param>
    /// <param name="memberOfAValue">Whether they were read from a member of a value.</param>
    private bool IsRepeatedValue(VisitedPair pair, bool memberOfAValue)
    {
        var insideItsOwnType = false;
        for (var i = _activeValues.Count - 1; i >= Math.Max(0, _activeValues.Count - RepeatedValueWindow); i--)
        {
            if (!_activeValues[i].HasSameTypesAs(pair))
                continue;

            if (_activeValues[i].HasSameBitsAs(pair))
                return true;

            insideItsOwnType = true;
        }

        if (!insideItsOwnType)
            return false;

        // Nothing can differ between the two, however far their computed members go on.
        if (pair.IsOneValueTwice)
            return true;

        // A value can't store another of its type, so this one was computed. Several such members (a vector's Negated,
        // Normalized and Perpendicular) lead to the same few values by very many ways.
        if (!memberOfAValue)
            return false;

        _visitedValues ??= [];
        for (var i = _visitedValues.Count - 1; i >= Math.Max(0, _visitedValues.Count - RepeatedValueWindow); i--)
        {
            if (_visitedValues[i].HasSameBitsAs(pair))
                return true;
        }

        _visitedValues.Add(pair);
        return false;
    }

    /// <summary>
    /// Whether there is stack left to compare another level with: enough for a shape to be made, members to be read and
    /// an exception to be thrown.
    /// </summary>
    private static bool HasSufficientStack()
    {
#if NET8_0_OR_GREATER
        return RuntimeHelpers.TryEnsureSufficientExecutionStack();
#else
        try
        {
            RuntimeHelpers.EnsureSufficientExecutionStack();
            return true;
        }
        catch (InsufficientExecutionStackException)
        {
            return false;
        }
#endif
    }

    /// <summary>
    /// Reports where the comparison was stopped, after as many of the differences found before it as a message shows.
    /// The others are dropped, not counted: values that nest without end can differ at every level.
    /// </summary>
    private void AddStop(NestedTooDeeplyException stopped)
    {
        _wasStopped = true;

        var limit = ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages;
        var dropped = _differences.Count - limit;
        if (dropped > 0)
            _differences.RemoveRange(limit, dropped);
        _equalByOwnEquality.RemoveAll(note => note.FirstDifference >= limit);

        _differences.Add(new(
            EquivalencyDifferenceKind.NestedTooDeeply,
            stopped.Path,
            expected: null,
            actual: null,
            TypeDisplayName.Full(stopped.Type)));

        for (var i = 0; i < _differences.Count; i++)
            _differences[i] = _differences[i].ShowingValuesAs(SafeToWrite);
    }

    /// <summary>
    /// What is shown of a value when a comparison was stopped, or has no shape: a leaf itself, or else its type. A
    /// value that nests without end can have a <c>ToString</c> that does too, as a record's writes its members.
    /// </summary>
    private object? SafeToWrite(object? value) => value switch
    {
        null => null,
        List<object?> items => items.ConvertAll(item => item is List<object?> ? item.GetType() : SafeToWrite(item)),
        _ => LeafOrType(Unions.Unwrap(value))
    };

    private object? LeafOrType(object? value) =>
        value is null || _shapes.GetShape(value.GetType())?.Kind == EquivalencyNodeKind.Leaf ? value : value.GetType();

    /// <summary>Ends a comparison that is running out of stack.</summary>
    private sealed class NestedTooDeeplyException(EquivalencyPath path, Type type) : Exception
    {
        public EquivalencyPath Path { get; } = path;

        public Type Type { get; } = type;
    }

    [MethodImpl(SmallFrames)]
    private void CompareComplex(object actual, object expected, EquivalencyTypeShape shape, Type? actualDeclaredType, EquivalencyPath path)
    {
        var before = new Mark(_differences.Count, _equalByOwnEquality.Count);

        if (!CompareMembers(actual, expected, shape, actualDeclaredType, path, out var differingMembers))
            AddDifference(EquivalencyDifferenceKind.VacuousComparison, path, expected, actual, _isTrial ? null : TypeDisplayName.Full(shape.Type));
        else if (differingMembers is not null)
            ConsultOwnEquality(actual, expected, shape, path, before, differingMembers);
    }

    /// <summary>
    /// Compares the members of <paramref name="shape"/>: every member of a complex type, or the members a
    /// collection type declares beyond its items. Returns whether any member was compared, rather than left out, and
    /// gives the name of each member that differed, or null when none did. A trial gives none: the names only change what a
    /// failure says.
    /// </summary>
    [MethodImpl(SmallFrames)]
    private bool CompareMembers(object actual, object expected, EquivalencyTypeShape shape, Type? actualDeclaredType, EquivalencyPath path, out List<string>? differingMembers)
    {
        differingMembers = null;
        if (shape.Members.Count == 0)
            return false;

        var actualType = ProxiedType.Of(actual.GetType());
        var actualShape = shape;
        if (actualType != shape.Type && !TryGetShape(actual, actualDeclaredType, path, out actualShape))
            return true; // There are members to compare, even if they can't be.

        var comparedAny = false;
        var ignored = _ignored;
        for (var i = 0; i < shape.Members.Count; i++)
        {
            var member = shape.Members[i];
            if (_options.MembersToIgnore.Contains(member.Name) || ignored?.Below(member.Name) is { IsEnd: true })
                continue;

            comparedAny = true;

            var differencesBefore = _differences.Count;
            var memberStep = path.StepToMember(member.Name);
            if (!TryFindMember(actual, actualType, actualShape, member.Name, actualDeclaredType, memberStep, out var actualMember))
                continue;

            if (actualMember is null)
            {
                AddDifference(EquivalencyDifferenceKind.MissingMember, PathTo(memberStep), member.Name, actual, _isTrial ? null : TypeDisplayName.Full(actualType));
            }
            else if (TryReadMembers(actualMember, actual, member, expected, memberStep, out var actualValue, out var expectedValue))
            {
                _ignored = ignored?.Below(member.Name);
                CompareNodes(actualValue, expectedValue, new(actualMember.DeclaredType, member.DeclaredType, byAValue: actual is ValueType && expected is ValueType), memberStep);
                _ignored = ignored;
            }

            if (_trialFailed)
                break;

            if (_differences.Count > differencesBefore)
                (differingMembers ??= []).Add(member.Name);
        }

        return comparedAny;
    }

    /// <summary>
    /// Finds the member an expectation asks for, or null when there is none. A proxy may have one that the class it
    /// stands in for lacks, so the proxy's own shape is asked too. When there is no shape for it, whether it has the
    /// member isn't known, and this returns false, or finds it as <see cref="StandInForMissing"/> says.
    /// </summary>
    private bool TryFindMember(object actual, Type actualType, EquivalencyTypeShape actualShape, string name, Type? declaredType, in EquivalencyStep step, out EquivalencyMemberShape? member)
    {
        if (!TryFindMember(actualShape, name, step, out member))
            return false;

        var ownType = actual.GetType();
        return member is not null ||
               ownType == actualType ||
               TryGetShape(ownType, declaredType, step, out var ownShape) && TryFindMember(ownShape, name, step, out member);
    }

    private bool TryFindMember(EquivalencyTypeShape shape, string name, in EquivalencyStep step, out EquivalencyMemberShape? member)
    {
        var known = shape.KnowsMembers ? shape : StandInForMissing(shape.Type, step, $" to read '{name}' from");
        member = known?.FindMember(name);
        return known is not null;
    }

    /// <summary>
    /// Compares the items of two collections: two dictionaries by key, and any other two in order, unless order
    /// isn't to be compared (see <see cref="OrderIsIgnored"/>).
    /// </summary>
    [MethodImpl(SmallFrames)]
    private void CompareCollections(object actual, object expected, EquivalencyTypeShape shape, Type? actualDeclaredType, EquivalencyPath path)
    {
        // A provider with a closed set of shapes may have none for the actual value. When that can be enumerated, it may
        // be a set or a dictionary, whose order isn't compared, so guessing could give the wrong answer.
        EquivalencyTypeShape? actualShape;
        if (actual is not IEnumerable or string)
            actualShape = _shapes.GetShape(ProxiedType.Of(actual.GetType()), actualDeclaredType);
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

    [MethodImpl(SmallFrames)]
    private void CompareSequences(object actual, object expected, EquivalencyTypeShape shape, EquivalencyTypeShape? actualShape, in DeclaredTypes elementType, EquivalencyPath path)
    {
        if (!TryGetItems(actual, expected, shape, actualShape, path, out var actualList, out var expectedList))
            return;

        var before = _differences.Count;
        var differingItems = _isTrial ? null : new List<int>();
        for (var i = 0; i < actualList.Count && !_trialFailed; i++)
        {
            var beforeItem = _differences.Count;
            CompareNodes(actualList[i], expectedList[i], elementType, path.StepToElement(i));

            // An item that isn't a plain value counts even when it is equal, as showing the sequences writes it out.
            if (!EquivalencyDifference.IsPlainOrNull(actualList[i]) || !EquivalencyDifference.IsPlainOrNull(expectedList[i]))
                differingItems = null;
            else if (_differences.Count > beforeItem && !_differences[beforeItem].IsBetweenPlainValues)
                differingItems = null;
            else if (_differences.Count > beforeItem)
                differingItems?.Add(i);
        }

        if (differingItems is not null)
            FoldItems(actualList, expectedList, differingItems, path, before);
    }

    /// <summary>
    /// Reports the differing items of two sequences of plain values as one difference, which shows both sequences and
    /// marks the items, when there are more than a message shows. Listing them would leave most out, at several lines
    /// each. They are still listed when none of them is among the items a message shows of a sequence, or when the two
    /// sides of one that is read the same: only a listed item says how they differ.
    /// </summary>
    private void FoldItems(List<object?> actual, List<object?> expected, List<int> differingItems, EquivalencyPath path, int before)
    {
        if (differingItems.Count <= ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages ||
            differingItems[0] >= ShouldlyConfiguration.MaxEnumerableItemsInMessages)
            return;

        // Each differing item is one difference, in the same order.
        for (var i = 0; i < differingItems.Count && differingItems[i] < ShouldlyConfiguration.MaxEnumerableItemsInMessages; i++)
        {
            if (_differences[before + i].Detail is not null)
                return;
        }

        _differences.RemoveRange(before, _differences.Count - before);
        _differences.Add(new(EquivalencyDifferenceKind.ItemsMismatch, path, expected, actual, differingItems: differingItems));
    }

    private void CompareMultidimensionalArrays(object actual, object expected, in DeclaredTypes elementType, EquivalencyPath path)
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
                    PathTo(path.StepToMember($"GetLength({dimension})")),
                    expectedArray.GetLength(dimension),
                    actualArray.GetLength(dimension));
                return;
            }
        }

        var expectedFlat = expectedArray.Cast<object?>().ToList();
        var actualFlat = actualArray.Cast<object?>().ToList();
        for (var i = 0; i < expectedFlat.Count && !_trialFailed; i++)
        {
            CompareNodes(actualFlat[i], expectedFlat[i], elementType, path.StepToElement(expectedArray, i));
        }
    }

    private void CompareUnordered(object actual, object expected, EquivalencyTypeShape shape, EquivalencyTypeShape? actualShape, DeclaredTypes elementType, EquivalencyPath path)
    {
        if (!TryGetItems(actual, expected, shape, actualShape, path, out var actualList, out var expectedList))
            return;

        // Pair expected elements to distinct equivalent actual elements with maximum bipartite
        // matching, so a complete pairing is found whenever one exists. A greedy first-match can
        // otherwise orphan an expected element whose only equivalent partner was already claimed.
        var matchOfExpected = MatchByEquivalence(
            expectedList.Count,
            actualList.Count,
            (e, a) => IsEquivalent(actualList[a], expectedList[e], elementType, path.StepToItself()));
        if (matchOfExpected is null)
            return;

        for (var i = 0; i < expectedList.Count; i++)
        {
            if (matchOfExpected[i] < 0)
                AddDifference(EquivalencyDifferenceKind.MissingElement, path, expectedList[i], actual);
        }
    }

    /// <summary>Lists the items of two collections. When they can't be paired up, that is a difference.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool TryGetItems(
        object actual,
        object expected,
        EquivalencyTypeShape shape,
        EquivalencyTypeShape? actualShape,
        EquivalencyPath path,
        [NotNullWhen(true)] out List<object?>? actualList,
        [NotNullWhen(true)] out List<object?>? expectedList)
    {
        actualList = null;
        expectedList = null;
        if (!TryGetActualElements(actual, actualShape, out var actualElements))
        {
            AddUnequal(path, expected, actual);
            return false;
        }

        expectedList = shape.GetElements(expected).Cast<object?>().ToList();
        actualList = actualElements.Cast<object?>().ToList();
        if (actualList.Count == expectedList.Count)
            return true;

        AddDifference(EquivalencyDifferenceKind.ValueMismatch, PathToCount(path), expectedList.Count, actualList.Count);
        return false;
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

    private void CompareOrderedDictionaries(object actual, object expected, EquivalencyTypeShape shape, EquivalencyTypeShape actualShape, EquivalencyPath path)
    {
        var expectedEntries = shape.GetEntries(expected).ToList();
        var actualEntries = actualShape.GetEntries(actual).ToList();

        if (actualEntries.Count != expectedEntries.Count)
        {
            AddDifference(EquivalencyDifferenceKind.ValueMismatch, PathToCount(path), expectedEntries.Count, actualEntries.Count);
            return;
        }

        var keyTypes = new DeclaredTypes(actualShape.KeyType, shape.KeyType);
        var valueTypes = new DeclaredTypes(actualShape.ValueType, shape.ValueType);
        for (var i = 0; i < expectedEntries.Count && !_trialFailed; i++)
        {
            var entryPath = PathTo(path.StepToElement(i));
            CompareNodes(actualEntries[i].Key, expectedEntries[i].Key, keyTypes, entryPath.StepToMember("Key"));
            if (!_trialFailed)
                CompareNodes(actualEntries[i].Value, expectedEntries[i].Value, valueTypes, entryPath.StepToMember("Value"));
        }
    }

    private void CompareDictionaries(object actual, object expected, EquivalencyTypeShape shape, EquivalencyTypeShape actualShape, EquivalencyPath path)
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
        bool? KeysMatch(int e, int a) => IsEquivalent(actualEntries[a].Key, expectedEntries[e].Key, keyTypes, path.StepToItself());

        // Values that differ rule out a pair even when its keys can't be compared: null & false is false.
        bool? EntriesMatch(int e, int a)
        {
            var keysMatch = KeysMatch(e, a);
            return keysMatch == false
                ? false
                : keysMatch & IsEquivalent(actualEntries[a].Value, expectedEntries[e].Value, valueTypes, path.StepToKey(expectedEntries[e].Key));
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

            var keyStep = path.StepToKey(expectedEntries[i].Key);
            var (actualValue, expectedValue) = (actualEntries[matchIndex].Value, expectedEntries[i].Value);

            // The values under a key are shown together. Compared as any two arrays are, one value too many would be
            // reported as a difference of counts, without the values.
            if (actual is NameValueCollection && expected is NameValueCollection && IsEquivalent(actualValue, expectedValue, valueTypes, keyStep) == false)
                AddDifference(EquivalencyDifferenceKind.ValueMismatch, PathTo(keyStep), expectedValue, actualValue);
            else
                CompareNodes(actualValue, expectedValue, valueTypes, keyStep);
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
    private bool? IsEquivalent(object? actual, object? expected, in DeclaredTypes declared, in EquivalencyStep step)
    {
        // A trial that runs out of stack ends the comparison, and the failure says where, so the two are compared again to
        // find that out. That isn't done in the catch block, which can run with the stack it caught the exception from.
        EquivalencyComparison? trial = null;
        try
        {
            trial = Try(actual, expected, declared, step, _isTrial && _tracksPaths || _missing.OfPair is not null);
        }
        catch (NestedTooDeeplyException) when (!_isTrial)
        {
        }

        trial ??= Try(actual, expected, declared, step, tracksPaths: true);
        if (trial._trialFailed)
            return false;

        if (!trial._lacksShape)
            return true;

        _trialLackedShape = true;
        return null;
    }

    private EquivalencyComparison Try(object? actual, object? expected, in DeclaredTypes declared, in EquivalencyStep step, bool tracksPaths)
    {
        // Share the live ancestors. Entries are pushed and popped in CompareNodes, so they are restored
        // when this returns and sibling trials never observe each other's entries. The sub-comparison
        // still gets a fresh _visitedPairs, keeping each trial's shared-subgraph dedup independent - a
        // pair fully compared in one trial must be re-derived in another rather than assumed equal.
        var trial = new EquivalencyComparison(this, tracksPaths);
        trial.CompareNodes(actual, expected, declared, tracksPaths ? step : EquivalencyPath.Root.StepToItself());
        return trial;
    }

    /// <summary>
    /// Matches expected with actual elements by <paramref name="equivalent"/>, which gives null for two that can't be
    /// compared for want of a shape. Those are left unpaired. That is right when every element finds a partner without
    /// them, and also when some element, on either side, would have none even if they were all equivalent. Otherwise the result depends
    /// on the missing shapes, so the assertion throws, or, in a trial, this returns null.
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

        var ofOuterPair = _missing.OfPair;
        _missing.OfPair = null;
        try
        {
            _trialLackedShape = false;
            var matchOfExpected = MaximumMatching(expectedCount, actualCount, (e, a) => Compare(e, a) == true);
            if (!_trialLackedShape ||
                !matchOfExpected.Contains(-1) ||
                expectedCount != actualCount ||
                MaximumMatching(expectedCount, actualCount, (e, a) => Compare(e, a) != false).Contains(-1))
            {
                return matchOfExpected;
            }

            if ((_isTrial ? ofOuterPair : _missing.Needed) is { } needed)
            {
                matchOfExpected = MatchWithMissingShapes(matchOfExpected, actualCount, Compare, equivalent, needed);

                // Stopping without a missing shape to report would let the assertion pass. A getter that gives another
                // value the second time can lead here.
                if (EquivalencyShapes.ToFindMissing is not null || needed.Count == 0)
                    return matchOfExpected;
            }

            _lacksShape = true;
            return null;
        }
        finally
        {
            _missing.OfPair = ofOuterPair;
        }
    }

    /// <summary>
    /// Goes on from a matching that depends on missing shapes, to find which. Only those of the pairs it makes count, and
    /// of the elements left without a partner: two mocks may have been tried with each other before each was found to be
    /// its own partner.
    /// </summary>
    private int[] MatchWithMissingShapes(int[] start, int actualCount, Func<int, int, bool?> compare, Func<int, int, bool?> equivalent, List<MissingShape> needed)
    {
        var compared = new Dictionary<(int Expected, int Actual), (bool AreEquivalent, List<MissingShape> Missing)>();
        var matchOfExpected = MaximumMatching(start.Length, actualCount, (e, a) =>
        {
            if (compare(e, a) is { } known)
                return known;

            if (!compared.TryGetValue((e, a), out var result))
            {
                List<MissingShape> missing = _missing.OfPair = [];
                try
                {
                    result = (equivalent(e, a) == true, missing);
                }
                catch (Exception exception) when (missing.Count > 0 && !(_isTrial && exception is NestedTooDeeplyException))
                {
                    // It had only gone on to find other missing shapes.
                    result = (false, missing);
                }
                finally
                {
                    _missing.OfPair = null;
                }

                compared[(e, a)] = result;
            }

            return result.AreEquivalent;
        }, start);

        var deciding = compared
            .Where(pair => matchOfExpected[pair.Key.Expected] is var match && (match == pair.Key.Actual || match < 0 && !matchOfExpected.Contains(pair.Key.Actual)))
            .ToList();
        foreach (var missing in (deciding.Count > 0 ? deciding : compared.ToList()).SelectMany(pair => pair.Value.Missing))
        {
            if (needed.All(known => known.Type != missing.Type))
                needed.Add(missing);
        }

        return matchOfExpected;
    }

    /// <summary>
    /// Maximum bipartite matching between expected and actual elements, where
    /// <paramref name="canMatch"/>(e, a) reports whether expected element e can be paired with
    /// actual element a. Returns an array indexed by expected element giving its matched actual
    /// index, or -1 when it cannot be matched. It adds to the matching in <paramref name="start"/>, if given.
    ///
    /// A greedy first pass resolves the common case (everything matches, or a genuine mismatch)
    /// without a full N*N equivalence matrix; only the expected elements it leaves unmatched fall
    /// back to augmenting-path search, which can reshuffle earlier assignments to free a partner.
    /// This keeps the order-insensitive path close to greedy cost on normal inputs while still finding
    /// a complete matching whenever one exists.
    /// </summary>
    private static int[] MaximumMatching(int expectedCount, int actualCount, Func<int, int, bool> canMatch, int[]? start = null)
    {
        var matchOfActual = new int[actualCount];
        for (var actualIndex = 0; actualIndex < actualCount; actualIndex++)
            matchOfActual[actualIndex] = -1;

        for (var expectedIndex = 0; expectedIndex < start?.Length; expectedIndex++)
        {
            if (start[expectedIndex] >= 0)
                matchOfActual[start[expectedIndex]] = expectedIndex;
        }

        // Greedy warm-start: each expected element claims the first still-free equivalent actual.
        List<int>? unmatchedGreedily = null;
        for (var expectedIndex = 0; expectedIndex < expectedCount; expectedIndex++)
        {
            var matched = start?[expectedIndex] >= 0;
            for (var actualIndex = 0; actualIndex < actualCount && !matched; actualIndex++)
            {
                if (matchOfActual[actualIndex] < 0 && canMatch(expectedIndex, actualIndex))
                {
                    matchOfActual[actualIndex] = expectedIndex;
                    matched = true;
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
        EquivalencyPath path,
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
            // Noted for each of the type's values, as which of them the failure shows isn't known yet. A value inside
            // another of its type is noted first, and its differences can be left out when the outer one's are shown.
            _equalByOwnEquality.Add((shape.Type, before.Differences));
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

    /// <summary>Reads a member of both values. When either can't be read, that is a difference.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool TryReadMembers(
        EquivalencyMemberShape actualMember,
        object actual,
        EquivalencyMemberShape expectedMember,
        object expected,
        in EquivalencyStep step,
        out object? actualValue,
        out object? expectedValue)
    {
        var actualRead = TryReadMember(actualMember, actual, out actualValue, out var actualException);
        var expectedRead = TryReadMember(expectedMember, expected, out expectedValue, out var expectedException);
        if (actualRead && expectedRead)
            return true;

        AddDifference(
            EquivalencyDifferenceKind.MemberAccessFailed,
            PathTo(step),
            expectedValue,
            actualValue,
            expectedException: expectedException,
            actualException: actualException);
        return false;
    }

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
        if (ProxiedType.Of(actual.GetType()) != ProxiedType.Of(expected.GetType()))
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
    /// The shape of <paramref name="value"/>'s own type, or of the type it is a proxy for. A provider that knows a
    /// closed set of types can't always give one, and then the assertion throws: comparing by the shape of the declared
    /// type instead would compare fewer members than the value has, and pass when they differ.
    /// </summary>
    private bool TryGetShape(object value, Type? declaredType, in EquivalencyStep step, [NotNullWhen(true)] out EquivalencyTypeShape? shape) =>
        TryGetShape(ProxiedType.Of(value.GetType()), declaredType, step, out shape);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool TryGetShape(object value, Type? declaredType, EquivalencyPath path, [NotNullWhen(true)] out EquivalencyTypeShape? shape) =>
        TryGetShape(value, declaredType, path.StepToItself(), out shape);

    private bool TryGetShape(Type type, Type? declaredType, in EquivalencyStep step, [NotNullWhen(true)] out EquivalencyTypeShape? shape)
    {
        shape = _shapes.GetShape(type, declaredType);
        if (shape is not null)
            return true;

        shape = StandInForMissing(type, step);
        return shape is not null;
    }

    /// <summary>
    /// Records that a type has no shape, and gives one to go on with where that can be found, as the assertion will throw
    /// whatever the outcome. In a trial it may not, unless this pair is known to matter (see <see cref="MatchByEquivalence"/>).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private EquivalencyTypeShape? StandInForMissing(Type type, in EquivalencyStep step, string? purpose = null)
    {
        EquivalencyTypeShape? standIn = null;
        if ((_isTrial ? _missing.OfPair : _missing.Needed) is { } found)
        {
            if (found.All(missing => missing.Type != type))
                found.Add(new(type, purpose ?? PlaceOf(step)));

            standIn = EquivalencyShapes.ToFindMissing?.GetShape(type);
        }

        _lacksShape |= standIn is null;
        return standIn;
    }

    private string PlaceOf(in EquivalencyStep step)
    {
        var segments = PathTo(step).ToSegments(SafeToWrite);
        return segments.Count == 0 ? "" : $" (at {string.Join(" > ", segments).Trim()})";
    }

    private void AddDifference(
        EquivalencyDifferenceKind kind,
        EquivalencyPath path,
        object? expected,
        object? actual,
        string? detail = null,
        Exception? expectedException = null,
        Exception? actualException = null,
        bool explainsValues = false)
    {
        if (_isTrial)
            _trialFailed = true;
        else
            _differences.Add(new(kind, path, expected, actual, detail, expectedException, actualException, explainsValues));
    }

    /// <summary>
    /// Adds two values compared as leaves, or with one null, whose failure says why they are unequal when they read the
    /// same. That is worked out for the failure, not here: it writes the values out, which may take more stack than
    /// there is.
    /// </summary>
    private void AddUnequal(EquivalencyPath path, object? expected, object? actual) =>
        AddDifference(EquivalencyDifferenceKind.ValueMismatch, path, expected, actual, explainsValues: true);

    /// <summary>
    /// The type a path names a node by: the type it was compared as, unless that is one of .NET's own internal
    /// types (<c>RuntimeType</c>, a LINQ iterator), which the type it is declared as says more plainly.
    /// </summary>
    private static Type TypeToName(Type comparedType, Type? declaredType) =>
        declaredType is not null &&
        declaredType != comparedType &&
        declaredType != typeof(object) &&
        !comparedType.IsVisible &&
        comparedType.Namespace is { } @namespace &&
        (@namespace == "System" || @namespace.StartsWith("System.", StringComparison.Ordinal))
            ? declaredType
            : comparedType;

    // These aren't inlined, as a step takes room in the frame of a method that recurses (see SmallFrames).
    [MethodImpl(MethodImplOptions.NoInlining)]
    private EquivalencyPath PathToCount(EquivalencyPath path) =>
        PathTo(path.StepToMember("Count"));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private EquivalencyPath PathTo(in EquivalencyStep step) =>
        !_tracksPaths ? EquivalencyPath.Root : step.Kind == EquivalencyStepKind.None ? step.From! : new(step, null);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private EquivalencyPath PathTo(in EquivalencyStep step, Type comparedType, Type? declaredType) =>
        _tracksPaths ? new(step, TypeToName(comparedType, declaredType)) : EquivalencyPath.Root;

    /// <summary>
    /// The types the members or collections holding the two values declare them as, when known. They don't decide
    /// how a value is compared. They are passed to the shape provider, which may need them for a value whose own
    /// type it has no shape for, such as a LINQ iterator held as an <c>IEnumerable&lt;T&gt;</c>.
    /// </summary>
    private readonly struct DeclaredTypes(Type? actual, Type? expected, bool byAValue = false)
    {
        public Type? Actual { get; } = actual;

        public Type? Expected { get; } = expected;

        /// <summary>Whether they are declared by members of two values of value types.</summary>
        public bool ByAValue { get; } = byAValue;
    }

    /// <summary>
    /// Whether two boxed values hold the same bits, as <see cref="RuntimeHelpers.Equals(object, object)"/> says without
    /// calling their type's own <c>Equals</c>. Mono's calls the <c>Equals</c> of the objects they refer to, which can say
    /// that two different ones are equal. No two values are the same there: a value that leads back to itself is compared
    /// until the stack runs out, and the assertion fails, rather than passing on values that differ.
    /// </summary>
    private static class BoxedBits
    {
        private static readonly bool AreCompared = !RuntimeHelpers.Equals(new Holder(new()), new Holder(new()));

        public static bool Same(object x, object y) =>
            AreCompared && RuntimeHelpers.Equals(x, y);

        private readonly struct Holder(EqualToAny held)
        {
            public EqualToAny Held { get; } = held;
        }

        private sealed class EqualToAny
        {
            public override bool Equals(object? obj) => obj is EqualToAny;

            public override int GetHashCode() => 0;
        }
    }

    private readonly struct VisitedPair : IEquatable<VisitedPair>
    {
        private readonly object _actual;
        private readonly object _expected;

        // What was left out of the two depends on where they are in the paths to ignore.
        private readonly IgnoredPaths? _ignored;

        public VisitedPair(object actual, object expected, IgnoredPaths? ignored)
        {
            _actual = actual;
            _expected = expected;
            _ignored = ignored;
        }

        public bool HasSameTypesAs(VisitedPair other) =>
            _expected.GetType() == other._expected.GetType() && _actual.GetType() == other._actual.GetType();

        public bool HasSameBitsAs(VisitedPair other) =>
            _ignored == other._ignored && BoxedBits.Same(_expected, other._expected) && BoxedBits.Same(_actual, other._actual);

        public bool IsOneValueTwice => BoxedBits.Same(_expected, _actual);

        public bool Equals(VisitedPair other) =>
            ReferenceEquals(_actual, other._actual) && ReferenceEquals(_expected, other._expected) && _ignored == other._ignored;

        public override bool Equals(object? obj) =>
            obj is VisitedPair other && Equals(other);

        public override int GetHashCode() =>
            (RuntimeHelpers.GetHashCode(_actual) * 397) ^ RuntimeHelpers.GetHashCode(_expected);
    }
}
