using System.Collections.Concurrent;

namespace Shouldly.Internals;

/// <summary>
/// Refuses to compare two values of Newtonsoft.Json that no equality rule covers. A <c>JToken</c> enumerates its
/// children, and a single value has none, so without a rule any two single values would be equal, and an assertion on
/// them would pass whatever they hold.
/// </summary>
/// <remarks>
/// This is all Shouldly knows of Newtonsoft.Json, which it doesn't reference. What makes two tokens equal is for the
/// rule to say.
/// </remarks>
static class NewtonsoftJson
{
    private static readonly ConcurrentDictionary<Type, bool> IsTokenByType = new();

    [ThreadStatic]
    private static bool s_writingMessage;

    /// <summary>
    /// Lets tokens be compared until the result is disposed, by the code that writes a failure message. The check has
    /// failed already, and the message compares more than the check did: the items of values that a comparer of the
    /// caller's compared whole, and those after the first difference. Throwing then would hide the failure.
    /// </summary>
    public static MessageScope WhileWritingAMessage() => new();

    public static void ThrowIfTokens(object expected, object actual)
    {
        // The same token twice is equal by any rule.
        if (!s_writingMessage && IsToken(expected) && IsToken(actual) && !ReferenceEquals(expected, actual))
        {
            throw new InvalidOperationException(
                $"Shouldly can't compare a {expected.GetType().Name} with a {actual.GetType().Name}, as no equality rule says when two Newtonsoft.Json tokens are equal. " +
                "Add this line to the setup of your test project, so that it runs once, before any test:" + Environment.NewLine +
                Environment.NewLine +
                "    ShouldlyConfiguration.UseEquality<JToken>(JToken.DeepEquals);" + Environment.NewLine +
                Environment.NewLine +
                "See https://docs.shouldly.org/documentation/equality/shouldbe#newtonsoft.json");
        }
    }

    // Every token is enumerable, and most values aren't, so most never have their type looked up.
    private static bool IsToken(object value) =>
        value is IEnumerable and not string && IsTokenByType.GetOrAdd(value.GetType(), static type => IsTokenType(type));

    private static bool IsTokenType(Type type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.FullName == "Newtonsoft.Json.Linq.JToken")
                return true;
        }

        return false;
    }

    public readonly struct MessageScope : IDisposable
    {
        private readonly bool _before;

        public MessageScope()
        {
            _before = s_writingMessage;
            s_writingMessage = true;
        }

        public void Dispose() => s_writingMessage = _before;
    }
}
