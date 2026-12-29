using System.ComponentModel;
using Shouldly.Internals;

namespace Shouldly;

/// <summary>
/// Where the code generated for a project's <c>ShouldlyEqualityRule</c> items registers its rules. Not meant to be
/// called from anywhere else: use <see cref="ShouldlyConfiguration.UseEquality{T}(Func{T, T, bool})"/>. Generated code
/// is compiled into other assemblies, so a member here can be added to but not changed or removed.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class EqualityRuleRegistry
{
    /// <summary>
    /// Registers a rule that decides only what no rule registered with <see cref="ShouldlyConfiguration"/> covers.
    /// </summary>
    public static void AddDefault<T>(Func<T, T, bool> equal)
    {
        if (equal == null)
            throw new ArgumentNullException(nameof(equal));

        EqualityRules.AddDefault(equal);
    }
}
