using Shouldly.Equivalency;

namespace Shouldly.Internals.Failures;

/// <summary>
/// The Explanation: the line that says why <see cref="Equality"/> found two values unequal, for a failure message that
/// doesn't show it: the two values read the same, or they are sequences whose first difference takes finding. It
/// reads the step of Shouldly's rules that compared them from <see cref="Differences.Step"/>, the step the check took,
/// so what it names (an equality rule, a custom comparer, a difference in type, reference equality, the type's own
/// <c>Equals</c>) is what decided.
/// </summary>
/// <remarks>
/// An explanation is a courtesy. It reads members and calls <c>Equals</c> on values that have already failed an
/// assertion, so when any of that throws, the message goes without one.
/// </remarks>
static class ExplanationWording
{
    // A marker this near the start of a list is found at a glance. Past it, an index saves the counting.
    private const int FirstIndexWorthStating = 10;

    // How far into members and items an explanation follows a difference.
    private const int MaxDepth = 8;

    private const string ByCustomComparer = "the custom comparer says they are not equal";

    private const string ItemsInAnotherOrder = "the items are the same, in another order";

    /// <summary>
    /// The line that explains a failed comparison, or null when the message already shows why it failed.
    /// </summary>
    public static string? Explain(Differences differences)
    {
        try
        {
            return ExplainTopLevel(differences);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Why two values compared as leaves or with one null are unequal, without a leading conjunction, or null when
    /// the two already read differently.
    /// </summary>
    public static string? ExplainLeafOrNull(object? actual, object? expected)
    {
        try
        {
            if (!ReadTheSame(actual, expected))
                return null;

            if (NullEquivalence.IsNull(actual) || NullEquivalence.IsNull(expected))
                return NullMismatch(actual, expected)?.Render();

            if (Numbers.IsNumber(actual) && Numbers.IsNumber(expected))
                return ByNumbers(actual, expected).Render();

            return ByTheirOwnEquality(actual, expected, depth: 0).Render();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string? ExplainTopLevel(Differences differences)
    {
        var (actual, expected) = (differences.Actual, differences.Expected);
        if (NullEquivalence.IsNull(actual) || NullEquivalence.IsNull(expected))
        {
            if (differences.Equality.ComparesValuesItself)
                return ReadTheSame(actual, expected) ? $"but {ByCustomComparer}" : null;

            return NullMismatch(actual, expected) is { } nullFinding
                ? $"but {nullFinding.Render()}"
                : null;
        }

        // A comparer of the caller's judged the two whole. None of Shouldly's rules had a say.
        if (differences.Equality.ComparesValuesItself)
            return ReadTheSame(actual, expected) ? $"but {ByCustomComparer}" : null;

        switch (differences.Step?.Kind)
        {
            // An equality rule judged the two whole. Nothing else had a say.
            case EqualityStepKind.Rule:
                return ReadTheSame(actual, expected) ? $"but {ByRule(differences.Step.Value.RuleType!)}" : null;

            case EqualityStepKind.UnorderedCollection:
                return differences.Unordered is { } unordered && InUnordered(unordered, depth: 0) is { } unorderedFinding
                    ? $"but {unorderedFinding.Render()}"
                    : null;

            case EqualityStepKind.Sequence:
                return SameItemsInAnotherOrder(differences)
                    ? ItemsInAnotherOrder
                    : differences.InOrder is { } inOrder ? InSequences(inOrder, differences.Equality) : null;

            case EqualityStepKind.SelfEnumerable:
                return InSelfEnumerable(differences, depth: 0);

            case EqualityStepKind.ArrayShapeMismatch:
                return (actual is Array && expected is Array || ReadTheSame(actual, expected)) &&
                       ByStep(differences, depth: 0) is { } shapeFinding
                    ? $"but {shapeFinding.Render()}"
                    : null;

            default:
                return ReadTheSame(actual, expected) && ByStep(differences, depth: 0) is { } finding
                    ? $"but {finding.Render()}"
                    : null;
        }
    }

    private static string? InSequences(SequenceDifference found, Equality comparison)
    {
        if (found.FirstIndex is not { } index)
        {
            return found.CutShort
                ? $"the first difference is after the {ShouldlyConfiguration.MaxEnumerableItemsInMessages} items shown"
                : null;
        }

        var where = $"first difference at index {index}";
        if (found.FirstIsPair && ReadTheSame(found.FirstActual, found.FirstExpected))
        {
            var finding = comparison.ComparesElementsItself
                ? new(ByCustomComparer)
                : ByShouldlyEquality(found.FirstActual, found.FirstExpected, depth: 1);
            return finding is null ? where : $"{where}: {finding.Render()}";
        }

        return index >= FirstIndexWorthStating ? where : null;
    }

    private static bool SameItemsInAnotherOrder(Differences differences) =>
        differences.Equality is { IgnoresOrder: false, UsesCustomComparer: false, Case: null, Tolerance: null } &&
        differences.Unpaired is { ActualCutShort: false, ExpectedCutShort: false, OnlyInActual.Count: 0, OnlyInExpected.Count: 0 };

    // A value that enumerates its own kind is told apart by its own equality when that fails, and otherwise by its
    // items, as a sequence is.
    private static string? InSelfEnumerable(Differences differences, int depth)
    {
        var (actual, expected) = (differences.Actual!, differences.Expected!);
        var originalActual = CapturedSequence.Original(actual);
        var originalExpected = CapturedSequence.Original(expected);

        if (!EqualityComparer<object?>.OwnEquality(originalExpected, originalActual))
            return $"but {ByTheirOwnEquality(originalActual, originalExpected, depth).Render()}";

        if (differences.InOrder is not { FirstIndex: { } index } found)
            return null;

        var where = $"first difference at index {index}";
        if (found.FirstIsPair && ReadTheSame(found.FirstActual, found.FirstExpected))
        {
            var finding = ByShouldlyEquality(found.FirstActual, found.FirstExpected, depth + 1);
            return finding is null ? where : $"{where}: {finding.Render()}";
        }

        return found.FirstIsPair
            ? $"{where}: {Differ(found.FirstActual, found.FirstExpected)}"
            : where;
    }

    /// <summary>
    /// Why two values that read the same are unequal by Shouldly's own equality.
    /// </summary>
    private static Finding? ByShouldlyEquality(object? actual, object? expected, int depth)
    {
        if (depth > MaxDepth)
            return null;

        if (NullEquivalence.IsNull(actual) || NullEquivalence.IsNull(expected))
            return NullMismatch(actual, expected);

        return ByStep(Equality<object?>.Default.DifferencesBetween(actual, expected), depth);
    }

    /// <summary>
    /// Why two values that are neither null are unequal, by the step of Shouldly's rules that compared them.
    /// </summary>
    private static Finding? ByStep(Differences differences, int depth)
    {
        var (actual, expected) = (differences.Actual!, differences.Expected!);
        switch (differences.Step?.Kind)
        {
            case EqualityStepKind.Rule:
                return new(ByRule(differences.Step.Value.RuleType!));

            case EqualityStepKind.Union:
                return ByShouldlyEquality(Unions.Unwrap(actual), Unions.Unwrap(expected), depth + 1);

            case EqualityStepKind.Number:
                return ByNumbers(actual, expected);

            case EqualityStepKind.UnorderedCollection:
                return differences.Unordered is { } unordered ? InUnordered(unordered, depth + 1) : null;

            case EqualityStepKind.Sequence:
            {
                if (SameItemsInAnotherOrder(differences))
                    return new(ItemsInAnotherOrder);
                if (differences.InOrder is not { FirstIndex: { } index } found)
                    return null;

                var finding = found.FirstIsPair && ReadTheSame(found.FirstActual, found.FirstExpected)
                    ? ByShouldlyEquality(found.FirstActual, found.FirstExpected, depth + 1)
                    : null;
                return (finding ?? new("they differ")).Under($"[{index}]");
            }

            case EqualityStepKind.ArrayShapeMismatch:
                return actual is Array actualArray && expected is Array expectedArray
                    ? new($"their array dimensions differ (expected {ArrayDimensions(expectedArray)}, actual {ArrayDimensions(actualArray)})")
                    : ByTheirOwnEquality(actual, expected, depth);

            // A value whose type enumerates its own kind is told apart by its own equality when that fails, and
            // otherwise by its items, as a sequence is.
            case EqualityStepKind.SelfEnumerable:
            {
                var originalActual = CapturedSequence.Original(actual);
                var originalExpected = CapturedSequence.Original(expected);
                if (!EqualityComparer<object?>.OwnEquality(originalExpected, originalActual))
                    return ByTheirOwnEquality(originalActual, originalExpected, depth);
                if (differences.InOrder is not { FirstIndex: { } index } found)
                    return null;

                var finding = found.FirstIsPair && ReadTheSame(found.FirstActual, found.FirstExpected)
                    ? ByShouldlyEquality(found.FirstActual, found.FirstExpected, depth + 1)
                    : null;
                if (finding is not null)
                    return finding.Under($"[{index}]");

                return (found.FirstIsPair
                    ? new Finding(Differ(found.FirstActual, found.FirstExpected))
                    : new Finding("they differ")).Under($"[{index}]");
            }

            // A key/value pair or a tuple is compared item by item, each by Shouldly's equality.
            case EqualityStepKind.Tuple when Tuples.TryFindUnequalComponent(expected, actual, Equality<object?>.Default.Comparer, out var name, out var expectedComponent, out var actualComponent):
            {
                var finding = ReadTheSame(actualComponent, expectedComponent)
                    ? ByShouldlyEquality(actualComponent, expectedComponent, depth + 1)
                    : new(Differ(actualComponent, expectedComponent));
                return finding?.Under($".{name}");
            }

            default:
                return ByTheirOwnEquality(actual, expected, depth);
        }
    }

    /// <summary>
    /// Why two dictionaries are unequal, when the failure message doesn't show it: the first key whose two values
    /// read the same. What else tells two dictionaries or two sets apart, the message lists.
    /// </summary>
    private static Finding? InUnordered(UnorderedDifferences differences, int depth)
    {
        if (!differences.ByKey ||
            differences.Items.FirstOrDefault(difference => difference.Kind == UnorderedDifferenceKind.ValueDiffers) is not { } valueDiffers ||
            !ReadTheSame(valueDiffers.Actual, valueDiffers.Expected))
            return null;

        return ByShouldlyEquality(valueDiffers.Actual, valueDiffers.Expected, depth)?.Under($"[{valueDiffers.Item.ToStringAwesomely()}]");
    }

    /// <summary>
    /// Why two values that read the same are unequal by their types' own equality, which is all that compares them
    /// once Shouldly's rules have had their say, and all that compares the members of a record or a tuple.
    /// </summary>
    private static Finding ByTheirOwnEquality(object actual, object expected, int depth)
    {
        // A union member of a record.
        if (Unions.IsUnion(actual) || Unions.IsUnion(expected))
            return ByShouldlyEquality(Unions.Unwrap(actual), Unions.Unwrap(expected), depth + 1) ?? new(Differ(actual, expected));

        var actualType = TypeOf(actual);
        var expectedType = TypeOf(expected);
        var equalsDeclaredBy = OverriddenEquals.DeclaringType(CapturedSequence.Original(expected));

        if (actualType != expectedType)
        {
            // Two tuples, or two anonymous types, of different element types: say which element.
            var inMember = HaveOneGenericDefinition(actualType, expectedType) && ComparesMemberByMember(expectedType, equalsDeclaredBy)
                ? InMembers(actual, expected, depth)
                : null;
            return inMember ?? new($"they are different types (expected {TypeDisplayName.Full(expectedType)}, actual {TypeDisplayName.Full(actualType)})");
        }

        if (ComparesByReference(expectedType, equalsDeclaredBy))
        {
            // ShouldBeEquivalentTo is no way out for a type it has nothing to compare by: one with no public members
            // or opaque contents, which it refuses, or one it compares as a single value, with the Equals that has just said no.
            var advice = EquivalencyShapes.TryGetShape(ProxiedType.Of(expectedType)) is { Kind: EquivalencyNodeKind.Leaf or EquivalencyNodeKind.Opaque } or { Kind: EquivalencyNodeKind.Complex, Members.Count: 0 }
                ? ""
                : "; use ShouldBeEquivalentTo to compare members";
            return new($"they are different instances, and {TypeDisplayName.Short(expectedType)} compares by reference{advice}");
        }

        if (ComparesMemberByMember(expectedType, equalsDeclaredBy) && InMembers(actual, expected, depth) is { } memberFinding)
            return memberFinding;

        return new(ByOwnVerdict(actual, expected, expectedType, equalsDeclaredBy));
    }

    // Equality asks the members the runtime types define, but which one decided isn't recorded, so this states only
    // what calling them again bears out.
    private static string ByOwnVerdict(object actual, object expected, Type type, Type equalsDeclaredBy)
    {
        var definesEquals = type.IsValueType || equalsDeclaredBy != typeof(object) || TypeInspection.ImplementsForItself(type, typeof(IEquatable<>));
        if (definesEquals && Returns(() => !expected.Equals(actual)))
            return $"{TypeDisplayName.Short(type)}.Equals returned false";

        return $"they are not equal as {TypeDisplayName.Short(type)} compares them";
    }

    /// <summary>
    /// The first member whose values are unequal, and why, for a type whose equality compares its members with
    /// their own <c>Equals</c>. Null when no public member differs, or when the type's members can't be read.
    /// </summary>
    private static Finding? InMembers(object actual, object expected, int depth)
    {
        if (depth >= MaxDepth ||
            EquivalencyShapes.TryGetShape(expected.GetType()) is not { } expectedShape ||
            EquivalencyShapes.TryGetShape(actual.GetType()) is not { } actualShape ||
            expectedShape.Kind != EquivalencyNodeKind.Complex && !expectedShape.IsRecord)
            return null;

        try
        {
            foreach (var expectedMember in expectedShape.AllMembers)
            {
                if (actualShape.FindMember(expectedMember.Name) is not { } actualMember)
                    continue;

                var expectedValue = expectedMember.GetValue(expected);
                var actualValue = actualMember.GetValue(actual);
                if (Equals(expectedValue, actualValue))
                    continue;

                Finding finding;
                if (actualValue is not null && expectedValue is not null && ReadTheSame(actualValue, expectedValue))
                    finding = ByTheirOwnEquality(actualValue, expectedValue, depth + 1);
                else
                    finding = NullMismatch(actualValue, expectedValue) ?? new(Differ(actualValue, expectedValue));
                return finding.Under($".{expectedMember.Name}");
            }
        }
        catch (Exception)
        {
            // A member that can't be read: fall back to what is known of the value as a whole.
        }

        return null;
    }

    /// <summary>
    /// Whether a failure message shows the two values as the same text. The formatter tells some values apart by a
    /// decoration alone, which doesn't tell a reader what is different: the suffix of a numeric type, or the hash
    /// code that stands in for a type with no text of its own.
    /// </summary>
    private static bool ReadTheSame(object? actual, object? expected) =>
        actual.ToStringAwesomely() == expected.ToStringAwesomely() ||
        actual.ToStringUndecorated() == expected.ToStringUndecorated();

    private static Finding? NullMismatch(object? actual, object? expected)
    {
        var actualIsNull = NullEquivalence.IsNull(actual);
        var expectedIsNull = NullEquivalence.IsNull(expected);
        if (actualIsNull == expectedIsNull || !ReadTheSame(actual, expected))
            return null;

        return expectedIsNull
            ? new($"actual is {TypeDisplayName.Full(TypeOf(actual!))}, not null")
            : new($"expected is {TypeDisplayName.Full(TypeOf(expected!))}, not null");
    }

    // Numbers are compared across types by value (see Numbers), so two that read the same didn't fail because their
    // types differ: their exact numeric values differ (e.g. a binary floating-point approximation vs a decimal).
    private static Finding ByNumbers(object actual, object expected)
    {
        var actualType = TypeOf(actual);
        var expectedType = TypeOf(expected);
        return actualType != expectedType
            ? new($"their exact numeric values differ (expected {TypeDisplayName.Full(expectedType)}, actual {TypeDisplayName.Full(actualType)})")
            : new("their exact numeric values differ");
    }

    /// <summary>What a failure message says of two values that an equality rule judged unequal.</summary>
    public static string ByRule(Type ruleType) =>
        $"the equality rule for {TypeDisplayName.Short(ruleType)} says they are not equal";

    private static string Differ(object? actual, object? expected) =>
        $"they differ (expected {expected.ToStringAwesomely()}, actual {actual.ToStringAwesomely()})";

    // Equals is called on the expected value, as Equality calls it.
    private static bool Returns(Func<bool> verdict)
    {
        try
        {
            return verdict();
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static Type TypeOf(object value) =>
        CapturedSequence.Original(value).GetType();

    private static bool HaveOneGenericDefinition(Type one, Type other) =>
        one.IsGenericType && other.IsGenericType && one.GetGenericTypeDefinition() == other.GetGenericTypeDefinition();

    /// <summary>
    /// Whether nothing of <paramref name="type"/> defines equality, so that two instances are equal only when they
    /// are the same instance.
    /// </summary>
    private static bool ComparesByReference(Type type, Type equalsDeclaredBy) =>
        !type.IsValueType &&
        equalsDeclaredBy == typeof(object) &&
        !TypeInspection.ImplementsForItself(type, typeof(IEquatable<>));

    /// <summary>
    /// Whether the equality of <paramref name="type"/> is the compiler's or the runtime's, which compares each member
    /// with that member's own <c>Equals</c>: a tuple, an anonymous type, a record, or a struct that doesn't define
    /// equality of its own.
    /// </summary>
    private static bool ComparesMemberByMember(Type type, Type equalsDeclaredBy) =>
        Tuples.ComparesItemByItem(type) ||
        TypeInspection.IsAnonymous(type) ||
        TypeInspection.IsRecord(type) ||
        (type.IsValueType && !TypeInspection.DefinesEquality(type, equalsDeclaredBy));

    private static string ArrayDimensions(Array array) =>
        $"[{string.Join(", ", Enumerable.Range(0, array.Rank).Select(array.GetLength))}]";

    /// <summary>
    /// What decided that two values are unequal, and where in them it was decided: a path of members and indexes
    /// from the values a failure message shows.
    /// </summary>
    private sealed class Finding(string reason, string path = "")
    {
        public Finding Under(string step) => new(reason, step + path);

        public string Render() =>
            path.TrimStart('.') is { Length: > 0 } at ? $"at {at}, {reason}" : reason;
    }
}
