using System.Runtime.CompilerServices;
using static Shouldly.Tests.CommonWaitDurations;

namespace Shouldly.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        ShouldlyConfiguration.DefaultTaskTimeout = LongWait;

#if !NETFRAMEWORK
        // The approved files are shared, but each run writes, reads back and deletes received files of its own.
        // .NET Framework keeps the default names, which are its own as only one project runs on it: some are close
        // to its limit of 260 characters for a path.
        ShouldMatchConfiguration.ShouldMatchApprovedDefaults.WithFilenameGenerator((method, discriminator, type, extension) =>
        {
            var run = type == "received" ? $".{TestRun.Name}" : "";
            return $"{method.SourceFileName}.{method.MethodName}{discriminator}{run}.{type}.{extension}";
        });
#endif

        // Equality rules, registered before any test runs as a consumer would. Strange emulates JValue (an empty
        // enumerable of itself that overrides Equals); Node emulates JToken as a whole (an abstract base whose
        // subtypes compare by reference but have a static DeepEquals); CaseInsensitiveLeaf tests that the most
        // specific rule wins; Shade is a value type whose nullable form must honour its rule too.
        ShouldlyConfiguration.UseEquality<Strange>((expected, actual) => expected.Equals(actual));
        ShouldlyConfiguration.UseEquality<Shade>(ShadeEquality.Equal);
        ShouldlyConfiguration.UseEquality<IdBag>((expected, actual) => expected.Equals(actual));
        ShouldlyConfiguration.UseEquality<TagBag>((expected, actual) => expected.Equals(actual));
        ShouldlyConfiguration.UseEquality<Node>(Node.DeepEquals);
        ShouldlyConfiguration.UseEquality<CaseInsensitiveLeaf>((expected, actual) =>
            string.Equals(expected.Text, actual.Text, StringComparison.OrdinalIgnoreCase));

        // Label is a union: a rule for the union's own type decides before what it holds is compared.
        ShouldlyConfiguration.UseEquality<Label>((expected, actual) =>
            string.Equals(expected.Value?.ToString(), actual.Value?.ToString(), StringComparison.OrdinalIgnoreCase));

        // Arm the global trip-wire so that any assertion that falls back to stack-trace parsing
        // (instead of using the [CallerArgumentExpression]-supplied value) throws. Individual call
        // sites that legitimately need stack-walking (e.g. dynamic dispatch) opt out via
        // ShouldlyConfiguration.AllowStackWalking(); ShouldlyConfiguration.DisableSourceInErrors() also
        // suppresses the trip-wire because it explicitly opts out of stack-walking. The disposable
        // is deliberately not stored — the trip-wire stays armed for the entire test run.
        _ = ShouldlyConfiguration.AssertCallerArgumentExpressionIsUsed();
    }
}
