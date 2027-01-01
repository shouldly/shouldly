using Shouldly.Internals;

namespace Shouldly;

/// <summary>
/// Options controlling how <c>ShouldBeEquivalentTo</c> compares object graphs.
/// </summary>
public class EquivalencyOptions
{
    /// <summary>
    /// When true, collections are compared order-insensitively: every expected element must have
    /// an equivalent element in the actual collection, regardless of position. Dictionaries and sets
    /// are compared order-insensitively without it, against each other and against other collections,
    /// except that a sorted or ordered one is compared in order against a list or an array.
    /// </summary>
    public bool IgnoreOrder { get; set; }

    /// <summary>
    /// Members to skip: by name, wherever they appear in the compared object graphs, or by path, in one place only.
    /// </summary>
    /// <remarks>
    /// A path is the names of the members that lead there from the value under test, with dots between them:
    /// <c>"Profile.LastModified"</c>. It goes through collections without naming an item, so <c>"Orders.Id"</c> is the
    /// <c>Id</c> of every order, and through dictionaries without naming a key.
    /// </remarks>
    public ICollection<string> MembersToIgnore { get; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// The equality rules given to <see cref="UseEquality{T}(Func{T, T, bool})"/>, which the comparison consults
    /// before the rules registered with <see cref="ShouldlyConfiguration.UseEquality{T}(Func{T, T, bool})"/>.
    /// </summary>
    internal EqualityRuleSet Rules { get; private set; } = EqualityRuleSet.Empty;

    /// <summary>
    /// Decides, for this comparison only, whether two values of type <typeparamref name="T"/> are equal: to compare
    /// timestamps within a tolerance, strings ignoring case, or a type by what makes it the same rather than by its
    /// members. For example:
    /// <code>new EquivalencyOptions().UseEquality&lt;DateTime&gt;((expected, actual) =&gt; (expected - actual).Duration() &lt;= TimeSpan.FromSeconds(1))</code>
    /// </summary>
    /// <remarks>
    /// The rule applies wherever the comparison meets two values that are both instances of <typeparamref name="T"/>,
    /// including subtypes and implementations, at any depth: members, collection elements, and dictionary keys and
    /// values. Two values it covers are compared by the rule, as one value, and not member by member or item by item,
    /// so <see cref="MembersToIgnore"/> and <see cref="IgnoreOrder"/> don't reach inside them.
    /// <paramref name="equal"/> is called with the expected value first and never with <c>null</c>. When several of
    /// these rules apply, the one for the most specific type wins; of equally specific ones, the one added last.
    /// These rules are asked before the ones registered with
    /// <see cref="ShouldlyConfiguration.UseEquality{T}(Func{T, T, bool})"/>, which are only asked about values none
    /// of these covers.
    /// </remarks>
    /// <returns>These options, so that calls can be chained.</returns>
    public EquivalencyOptions UseEquality<T>(Func<T, T, bool> equal)
    {
        if (equal == null)
            throw new ArgumentNullException(nameof(equal));

        Rules = Rules.With(equal);
        return this;
    }

    /// <summary>
    /// Decides, for this comparison only, whether two values of type <typeparamref name="T"/> are equal by
    /// <paramref name="comparer"/>. For example, to compare every string ignoring case:
    /// <code>new EquivalencyOptions().UseEquality(StringComparer.OrdinalIgnoreCase)</code>
    /// See <see cref="UseEquality{T}(Func{T, T, bool})"/>.
    /// </summary>
    /// <returns>These options, so that calls can be chained.</returns>
    public EquivalencyOptions UseEquality<T>(IEqualityComparer<T> comparer)
    {
        if (comparer == null)
            throw new ArgumentNullException(nameof(comparer));

        return UseEquality<T>(comparer.Equals);
    }

    /// <summary>
    /// Compares <typeparamref name="T"/> (and its subtypes) by its own equality (<see cref="IEquatable{T}"/> or
    /// <see cref="object.Equals(object)"/>, called on the expected value) instead of member by member, for this
    /// comparison only.
    /// </summary>
    /// <returns>These options, so that calls can be chained.</returns>
    public EquivalencyOptions UseOwnEquality<T>() =>
        UseOwnEquality(typeof(T));

    /// <summary>
    /// Compares <paramref name="type"/> by its own equality (<see cref="IEquatable{T}"/> or
    /// <see cref="object.Equals(object)"/>, called on the expected value) instead of member by member, for this
    /// comparison only. <paramref name="type"/> may be a closed type or an open generic type definition such as
    /// <c>typeof(Result&lt;,&gt;)</c>.
    /// </summary>
    /// <returns>These options, so that calls can be chained.</returns>
    public EquivalencyOptions UseOwnEquality(Type type)
    {
        Rules = Rules.WithOwnEquality(type);
        return this;
    }

    /// <summary>
    /// Compares every type matching <paramref name="predicate"/> by its own equality (<see cref="IEquatable{T}"/>
    /// or <see cref="object.Equals(object)"/>, called on the expected value) instead of member by member, for this
    /// comparison only.
    /// </summary>
    /// <returns>These options, so that calls can be chained.</returns>
    public EquivalencyOptions UseOwnEquality(Func<Type, bool> predicate)
    {
        Rules = Rules.WithOwnEquality(predicate);
        return this;
    }
}
