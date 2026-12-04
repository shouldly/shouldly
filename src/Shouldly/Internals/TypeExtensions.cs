namespace Shouldly;

static class TypeExtensions
{
    public static bool TryGetEnumerable(this object obj, [NotNullWhen(true)] out IEnumerable? enumerable)
    {
        if (obj is IEnumerable sequence)
        {
            enumerable = sequence;
            return true;
        }

        if (TryGetMemoryArray(obj, out var array))
        {
            enumerable = array;
            return true;
        }

        enumerable = null;
        return false;
    }

    // Memory<T>/ReadOnlyMemory<T> don't implement IEnumerable, so the boxed value
    // can't be enumerated directly. We invoke their public ToArray() method via
    // reflection on the already-closed generic type — no MakeGenericMethod is
    // needed, so this path is safe under native AOT. ToArray allocates once per
    // call, which is acceptable for the failure-message formatting path; the
    // equality path uses Memory<T>-typed ShouldBe overloads that walk the Span
    // directly without allocating.
    // Without these, NativeAOT drops ToArray's metadata and GetMethod finds nothing, so memories would be compared
    // by the array they wrap and formatted by their type name instead of their contents.
#if NET5_0_OR_GREATER
    [DynamicDependency(nameof(Memory<int>.ToArray), typeof(Memory<>))]
    [DynamicDependency(nameof(ReadOnlyMemory<int>.ToArray), typeof(ReadOnlyMemory<>))]
#endif
    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "Memory<T>.ToArray and ReadOnlyMemory<T>.ToArray are rooted by the DynamicDependency attributes above.")]
    private static bool TryGetMemoryArray(object obj, [NotNullWhen(true)] out Array? array)
    {
        var type = obj.GetType();
        if (type.IsGenericType)
        {
            var def = type.GetGenericTypeDefinition();
            if (def == typeof(Memory<>) || def == typeof(ReadOnlyMemory<>))
            {
                var toArray = type.GetMethod("ToArray", BindingFlags.Public | BindingFlags.Instance, binder: null, types: Type.EmptyTypes, modifiers: null);
                if (toArray is not null)
                {
                    array = (Array)toArray.Invoke(obj, null)!;
                    return true;
                }
            }
        }

        array = null;
        return false;
    }
}
