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
    private readonly ConcurrentDictionary<(Type Expected, Type Actual), Rule?> _ruleByTypes = new();
    private readonly Rule[] _rules;

    private EqualityRuleSet(Rule[] rules) => _rules = rules;

    public static EqualityRuleSet Empty { get; } = new([]);

    /// <summary>
    /// Whether the set holds no rule: the common case, checked first so that comparisons pay nothing for rules.
    /// </summary>
    public bool IsEmpty => _rules.Length == 0;

    /// <summary>
    /// A set holding these rules and <paramref name="equal"/>, as the rule for <typeparamref name="T"/>.
    /// </summary>
    public EqualityRuleSet With<T>(Func<T, T, bool> equal) =>
        new([.. _rules, new(typeof(T), (expected, actual) => equal((T)expected, (T)actual))]);

    /// <summary>
    /// Whether a rule could decide the equality of a value of <paramref name="type"/>, for the shortcuts that compare
    /// without consulting rules (hashing, the BCL's typed comparer). A <see cref="Nullable{T}"/> is judged by its
    /// underlying type, as its values box to that type when a rule is consulted.
    /// </summary>
    public bool CouldApplyTo(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        foreach (var rule in _rules)
        {
            if (rule.Type.IsAssignableFrom(type))
                return true;
        }

        return false;
    }

    /// <summary>
    /// When a rule applies to both values, sets <paramref name="result"/> to its verdict, and
    /// <paramref name="ruleType"/> to the type it was registered for, and returns <c>true</c>. A rule applies when
    /// both values are instances of its type; when several do, the most specific wins, and of equally specific (or
    /// unrelated) ones, the one added last. A value wrapped by captured sequence is judged as the sequence it
    /// captured.
    /// </summary>
    public bool TryDecide(object expected, object actual, [NotNullWhen(true)] out Type? ruleType, out bool result)
    {
        if (!IsEmpty)
        {
            expected = CapturedSequence.Original(expected);
            actual = CapturedSequence.Original(actual);

            if (_ruleByTypes.GetOrAdd((expected.GetType(), actual.GetType()), FindRule) is { } rule)
            {
                ruleType = rule.Type;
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
        var applicable = Array.FindAll(_rules, _ =>
            _.Type.IsAssignableFrom(types.Expected) && _.Type.IsAssignableFrom(types.Actual));

        // The last added of the rules that no other applicable rule is more specific than.
        return Array.FindLast(applicable, _ =>
            !Array.Exists(applicable, other => other.Type != _.Type && _.Type.IsAssignableFrom(other.Type)));
    }

    private sealed record Rule(Type Type, Func<object, object, bool> Equal);
}
