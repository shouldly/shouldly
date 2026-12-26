using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;

namespace Shouldly.Internals;

/// <summary>
/// Calls an <see cref="IEquatable{T}"/> implementation chosen from the runtime types of two values, for comparisons
/// where the static type has been lost or widened: the elements of a collection compared through the object comparer,
/// the items of a tuple, a <c>ShouldBe&lt;object&gt;</c>, or a <c>ShouldBe&lt;Base&gt;</c> holding derived values.
/// Without it, a type that implements <see cref="IEquatable{T}"/> without overriding <see cref="object.Equals(object)"/>
/// (CA1067, issue #825) falls back to reference equality there, or a base <see cref="IEquatable{T}"/> shadows a derived
/// one, while the same values compare equal wherever their runtime type is statically known.
/// </summary>
static class RuntimeEquality
{
    private static readonly ConcurrentDictionary<(Type Receiver, Type Argument), MethodInfo?> EqualsMethods = new();

    /// <summary>
    /// When <paramref name="x"/>'s runtime type implements <see cref="IEquatable{T}"/> for a <c>T</c> that
    /// <paramref name="y"/> is an instance of, sets <paramref name="result"/> to <c>x.Equals(y)</c> through that
    /// implementation and returns <c>true</c>. When several apply, the most derived <c>T</c> wins.
    /// </summary>
    public static bool TryEquals(object x, object y, out bool result)
    {
        var equals = EqualsMethods.GetOrAdd((x.GetType(), y.GetType()),
            static types => FindEqualsMethod(types.Receiver, types.Argument));
        result = equals is not null && (bool)Invoke(equals, x, y);
        return equals is not null;
    }

    private static object Invoke(MethodInfo method, object receiver, object argument)
    {
        try
        {
            return method.Invoke(receiver, [argument])!;
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            // Surface the user's own exception, as a direct call would.
            ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }

    // Without this, NativeAOT drops the interface's method metadata and GetMethod finds nothing.
#if NET5_0_OR_GREATER
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicMethods, typeof(IEquatable<>))]
#endif
    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Reads the interfaces of a type that has a live instance. If trimming removed an implementation, none is found and the comparison falls back to the steps after it.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "IEquatable<T>.Equals is rooted by the DynamicDependency attribute above.")]
    private static MethodInfo? FindEqualsMethod(Type receiver, Type argument)
    {
        Type? bestArgument = null;
        MethodInfo? best = null;

        foreach (var @interface in receiver.GetInterfaces())
        {
            if (!@interface.IsGenericType || @interface.GetGenericTypeDefinition() != typeof(IEquatable<>))
                continue;

            var to = @interface.GenericTypeArguments[0];
            if (!to.IsAssignableFrom(argument))
                continue;

            if (bestArgument is null || bestArgument.IsAssignableFrom(to))
            {
                bestArgument = to;
                best = @interface.GetMethod(nameof(IEquatable<object>.Equals));
            }
        }

        return best;
    }
}
