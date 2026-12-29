namespace Shouldly.Internals;

/// <summary>
/// The equality rules registered with <see cref="ShouldlyConfiguration.UseEquality{T}(Func{T, T, bool})"/>:
/// user-supplied definitions of equality for a type and its subtypes, which <see cref="Equality"/> consults before
/// its own rules, at any depth. <c>ShouldBeEquivalentTo</c> consults them too, before it walks a value, after the
/// rules its <see cref="EquivalencyOptions"/> carry.
/// </summary>
/// <remarks>
/// <para>
/// A default rule is one the user didn't write: the code generated for a <c>ShouldlyEqualityRule</c> item registers it
/// (see <see cref="EqualityRuleRegistry"/>). It decides only what no registered rule covers, however specific either is
/// and whichever came first.
/// </para>
/// <para>
/// Registration is copy-on-write: each one publishes a new, immutable <see cref="EqualityRuleSet"/>, so comparisons
/// running in parallel read a consistent set of rules without locking.
/// </para>
/// </remarks>
static class EqualityRules
{
    private static readonly object RegistrationLock = new();
    private static volatile EqualityRuleSet s_rules = EqualityRuleSet.Empty;
    private static volatile EqualityRuleSet s_defaults = EqualityRuleSet.Empty;

    /// <summary>
    /// Whether no rule is registered: the common case, checked first so that comparisons pay nothing for rules.
    /// </summary>
    public static bool IsEmpty => s_rules.IsEmpty && s_defaults.IsEmpty;

    public static void Add<T>(Func<T, T, bool> equal)
    {
        lock (RegistrationLock)
        {
            s_rules = s_rules.With(equal);
        }
    }

    /// <summary>
    /// Adds a default rule for <typeparamref name="T"/>. Each test assembly in a process registers its own, so one for a
    /// type that has a default already is left out.
    /// </summary>
    public static void AddDefault<T>(Func<T, T, bool> equal)
    {
        lock (RegistrationLock)
        {
            if (!s_defaults.HasRuleFor(typeof(T)))
                s_defaults = s_defaults.With(equal);
        }
    }

    public static void AddOwnEquality(Type type)
    {
        lock (RegistrationLock)
        {
            s_rules = s_rules.WithOwnEquality(type);
        }
    }

    public static void AddOwnEquality(Func<Type, bool> predicate)
    {
        lock (RegistrationLock)
        {
            s_rules = s_rules.WithOwnEquality(predicate);
        }
    }

    /// <summary>
    /// For tests: restores the rules registered now when the result is disposed, so a test can register a rule
    /// (for a type as common as <see cref="string"/>) without it outliving the test. Only safe in a test that runs
    /// alone, as the rule applies to every comparison while registered.
    /// </summary>
    internal static IDisposable RestoreAfterwards() => new Restorer(s_rules, s_defaults);

    private sealed class Restorer(EqualityRuleSet rules, EqualityRuleSet defaults) : IDisposable
    {
        public void Dispose()
        {
            lock (RegistrationLock)
            {
                s_rules = rules;
                s_defaults = defaults;
            }
        }
    }

    /// <inheritdoc cref="EqualityRuleSet.CouldApplyTo"/>
    public static bool CouldApplyTo(Type type) => s_rules.CouldApplyTo(type) || s_defaults.CouldApplyTo(type);

    /// <summary>
    /// When a registered rule applies to both values, sets <paramref name="result"/> to its verdict, and
    /// <paramref name="ruleType"/> to the type it was registered for, and returns <c>true</c> (see
    /// <see cref="EqualityRuleSet.TryDecide"/> for which rule applies). When none does, two JSON values are judged as
    /// JSON (see <c>JsonValues</c>), as if by a rule, and <paramref name="ruleType"/> is null. A default rule comes last.
    /// </summary>
    public static bool TryDecide(object expected, object actual, out Type? ruleType, out bool result)
    {
        expected = CapturedSequence.Original(expected);
        actual = CapturedSequence.Original(actual);

        if (s_rules.TryDecide(expected, actual, out ruleType, out result))
            return true;

#if NET8_0_OR_GREATER
        // What Shouldly knows without being told: System.Text.Json's values are compared as JSON.
        if (JsonValues.TryEquals(expected, actual, out result))
            return true;
#endif

        return s_defaults.TryDecide(expected, actual, out ruleType, out result);
    }
}
