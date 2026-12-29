using System.Collections.Concurrent;

namespace Shouldly.Internals;

/// <summary>
/// An immutable set of equality rules, each a user-supplied definition of equality for a type and its subtypes, and
/// which of them decides for two values. The rules registered with
/// <see cref="ShouldlyConfiguration.UseEquality{T}(Func{T, T, bool})"/> are one set (see <see cref="EqualityRules"/>);
/// the rules an <see cref="EquivalencyOptions"/> carries for one <c>ShouldBeEquivalentTo</c> are another.
/// </summary>
/// <remarks>
/// Adding a rule makes a new set, so comparisons running in parallel read a consistent set without locking.
/// </remarks>
sealed class EqualityRuleSet
{
    private static readonly Func<object, object, bool> OwnEqualityFunc =
        static (expected, actual) => EqualityComparer<object?>.OwnEquality(expected, actual);

    private readonly ConcurrentDictionary<(Type Expected, Type Actual), Rule?> _ruleByTypes = new();
    private readonly ConcurrentDictionary<Type, bool> _couldApplyByType = new();
    private readonly Rule[] _rules;

    private EqualityRuleSet(Rule[] rules) => _rules = rules;

    public static EqualityRuleSet Empty { get; } = new([]);

    /// <summary>
    /// Whether the set holds no rule: the common case, checked first so that comparisons pay nothing for rules.
    /// </summary>
    public bool IsEmpty => _rules.Length == 0;

    /// <summary>Whether a rule was added for exactly <paramref name="type"/>, rather than for a type it derives from.</summary>
    public bool HasRuleFor(Type type) =>
        Array.Exists(_rules, rule => rule.Type == type);

    /// <summary>
    /// A set holding these rules and <paramref name="equal"/>, as the rule for <typeparamref name="T"/>.
    /// </summary>
    public EqualityRuleSet With<T>(Func<T, T, bool> equal) =>
        new([.. _rules, Rule.ForClosedType(typeof(T), (expected, actual) => equal((T)expected, (T)actual))]);

    /// <summary>
    /// A set holding these rules and an own-equality rule for <paramref name="type"/>, which may be a closed type
    /// or an open generic type definition (such as <c>typeof(Result&lt;,&gt;)</c>).
    /// </summary>
    public EqualityRuleSet WithOwnEquality(Type type)
    {
        if (type == null)
            throw new ArgumentNullException(nameof(type));

        if (type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
            throw new ArgumentException(
                "Pass a closed type or an open generic type definition, such as typeof(Result<,>).",
                nameof(type));

        var rule = type.IsGenericTypeDefinition
            ? Rule.ForOpenGeneric(type, OwnEqualityFunc)
            : Rule.ForClosedType(type, OwnEqualityFunc);

        return new([.. _rules, rule]);
    }

    /// <summary>
    /// A set holding these rules and an own-equality rule for every type matching <paramref name="predicate"/>.
    /// </summary>
    public EqualityRuleSet WithOwnEquality(Func<Type, bool> predicate)
    {
        if (predicate == null)
            throw new ArgumentNullException(nameof(predicate));

        return new([.. _rules, Rule.ForPredicate(predicate, OwnEqualityFunc)]);
    }

    /// <summary>
    /// Whether a rule could decide the equality of a value of <paramref name="type"/>, for the shortcuts that compare
    /// without consulting rules (hashing, the BCL's typed comparer). A <see cref="Nullable{T}"/> is judged by its
    /// underlying type, as its values box to that type when a rule is consulted.
    /// </summary>
    public bool CouldApplyTo(Type type)
    {
        if (IsEmpty)
            return false;

        type = Nullable.GetUnderlyingType(type) ?? type;
        return _couldApplyByType.GetOrAdd(type, EvaluateCouldApplyTo);
    }

    private bool EvaluateCouldApplyTo(Type type)
    {
        foreach (var rule in _rules)
        {
            if (rule.CouldApplyTo(type))
                return true;
        }

        return false;
    }

    /// <summary>
    /// When a rule applies to both values, sets <paramref name="result"/> to its verdict, and
    /// <paramref name="ruleType"/> to the type it was registered for (or the expected value's type for a predicate
    /// rule), and returns <c>true</c>. A rule applies when both values match it; when several do, the most specific
    /// wins, and of equally specific (or unrelated) ones, the one added last. A value wrapped by captured sequence
    /// is judged as the sequence it captured.
    /// </summary>
    public bool TryDecide(object expected, object actual, [NotNullWhen(true)] out Type? ruleType, out bool result)
    {
        if (!IsEmpty)
        {
            expected = CapturedSequence.Original(expected);
            actual = CapturedSequence.Original(actual);

            var expectedType = expected.GetType();
            if (_ruleByTypes.GetOrAdd((expectedType, actual.GetType()), FindRule) is { } rule)
            {
                ruleType = rule.Type ?? expectedType;
                result = rule.Equal(expected, actual);
                return true;
            }
        }

        ruleType = null;
        result = false;
        return false;
    }

    private Rule? FindRule((Type Expected, Type Actual) types)
    {
        var applicable = Array.FindAll(_rules, rule =>
            rule.Matches(types.Expected) && rule.Matches(types.Actual));

        // The last added of the rules that no other applicable rule is more specific than.
        return Array.FindLast(applicable, candidate =>
            !Array.Exists(applicable, other => IsMoreSpecificThan(other, candidate)));
    }

    private static bool IsMoreSpecificThan(Rule other, Rule candidate) => (other.Kind, candidate.Kind) switch
    {
        (RuleKind.ClosedType, RuleKind.ClosedType) =>
            other.Type != candidate.Type && candidate.Type!.IsAssignableFrom(other.Type),

        (RuleKind.ClosedType, RuleKind.OpenGeneric) =>
            MatchesOpenGeneric(other.Type!, candidate.Type!),

        (RuleKind.ClosedType, RuleKind.Predicate) =>
            other.Type != typeof(object),

        (RuleKind.OpenGeneric, RuleKind.ClosedType) =>
            OpenGenericInheritsClosed(other.Type!, candidate.Type!),

        (RuleKind.OpenGeneric, RuleKind.OpenGeneric) =>
            other.Type != candidate.Type && MatchesOpenGeneric(other.Type!, candidate.Type!),

        (RuleKind.OpenGeneric, RuleKind.Predicate) =>
            true,

        (RuleKind.Predicate, RuleKind.ClosedType) =>
            candidate.Type == typeof(object),

        _ => false,
    };

    private static bool MatchesOpenGeneric(Type candidate, Type openGeneric)
    {
        for (var current = candidate; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == openGeneric)
                return true;
        }

        return openGeneric.IsInterface && ImplementsOpenGeneric(candidate, openGeneric);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the interfaces of a type that has a live instance or a registered rule type. If trimming removed an interface, the rule doesn't match through it.")]
    private static bool ImplementsOpenGeneric(Type candidate, Type openGeneric)
    {
        foreach (var @interface in candidate.GetInterfaces())
        {
            if (@interface.IsGenericType && @interface.GetGenericTypeDefinition() == openGeneric)
                return true;
        }

        return false;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the interfaces of a registered open generic rule type to order specificity against a non-generic interface rule.")]
    private static bool OpenGenericInheritsClosed(Type openGeneric, Type closedBase)
    {
        if (closedBase == typeof(object))
            return true;

        for (var current = openGeneric.BaseType; current is not null; current = current.BaseType)
        {
            if (current == closedBase)
                return true;
        }

        if (closedBase.IsInterface)
        {
            foreach (var @interface in openGeneric.GetInterfaces())
            {
                if (@interface == closedBase)
                    return true;
            }
        }

        return false;
    }

    private enum RuleKind
    {
        ClosedType,
        OpenGeneric,
        Predicate,
    }

    private sealed record Rule(RuleKind Kind, Type? Type, Func<Type, bool>? Predicate, Func<object, object, bool> Equal)
    {
        public static Rule ForClosedType(Type type, Func<object, object, bool> equal) =>
            new(RuleKind.ClosedType, type, null, equal);

        public static Rule ForOpenGeneric(Type openGeneric, Func<object, object, bool> equal) =>
            new(RuleKind.OpenGeneric, openGeneric, null, equal);

        public static Rule ForPredicate(Func<Type, bool> predicate, Func<object, object, bool> equal) =>
            new(RuleKind.Predicate, null, predicate, equal);

        public bool Matches(Type type) => Kind switch
        {
            RuleKind.ClosedType => Type!.IsAssignableFrom(type),
            RuleKind.OpenGeneric => MatchesOpenGeneric(type, Type!),
            _ => Predicate!(type),
        };

        public bool CouldApplyTo(Type type) => Kind switch
        {
            RuleKind.ClosedType => Type!.IsAssignableFrom(type),
            RuleKind.OpenGeneric => MatchesOpenGeneric(type, Type!) || !type.IsSealed,
            _ => !type.IsSealed || Predicate!(type),
        };
    }
}
