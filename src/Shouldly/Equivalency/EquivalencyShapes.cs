using Shouldly.Internals;

namespace Shouldly.Equivalency;

/// <summary>
/// Resolves the shape provider the equivalency engine uses. In the box this is the reflection
/// provider, gated behind the "Shouldly.Equivalency.IsReflectionEnabledByDefault" feature switch
/// (the same pattern as System.Text.Json's reflection default). Trimmed/AOT publishes can disable
/// the switch so the reflection path is removed entirely, and only the shapes registered by the
/// Shouldly.Equivalency.SourceGeneration package are left.
/// </summary>
internal static class EquivalencyShapes
{
    private const string ReflectionSwitchName = "Shouldly.Equivalency.IsReflectionEnabledByDefault";

    internal static bool IsReflectionEnabledByDefault =>
        !AppContext.TryGetSwitch(ReflectionSwitchName, out var enabled) || enabled;

    internal static IEquivalencyShapeProvider Current =>
        IsReflectionEnabledByDefault
            ? GetReflectionProvider()
            : RegisteredShapeProvider.Instance;

    /// <summary>
    /// The shape of <paramref name="type"/>, or null when there is none: reflection is switched off and the type isn't
    /// registered. For code that can do without a shape, such as a failure message.
    /// </summary>
    internal static EquivalencyTypeShape? TryGetShape(Type type)
    {
        try
        {
            return Current.GetShape(type);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <param name="type">The type that has no shape.</param>
    /// <param name="purpose">What the shape was needed for, and where.</param>
    internal static NotSupportedException NoShapeFor(Type type, string purpose) =>
        new($"ShouldBeEquivalentTo has no generated shape for {TypeDisplayName.Full(type)}{purpose}, and can't use reflection " +
            $"(the \"{ReflectionSwitchName}\" feature switch is off). Reference the Shouldly.Equivalency.SourceGeneration package, and " +
            (type.Name.Contains("AnonymousType")
                ? "create the anonymous type in the call to ShouldBeEquivalentTo, or in a local variable passed to it, with no member of a private type."
                : "put [GenerateEquivalencyShape] on the type or [assembly: GenerateEquivalencyShape(typeof(...))] in the test project."));

    [UnconditionalSuppressMessage("Trimming", "IL2026",
        Justification = "Guarded by the Shouldly.Equivalency.IsReflectionEnabledByDefault feature switch. " +
                        "Trimmed publishes that disable the switch stub this property to false (ILLink.Substitutions.xml), " +
                        "removing the reflection provider entirely; comparisons then require a registered shape.")]
    private static IEquivalencyShapeProvider GetReflectionProvider() =>
        RegisteredThenReflection.Instance;

    /// <summary>
    /// Uses the generated shapes there are, so that a test run with reflection exercises what a trimmed one would, and
    /// reflection for every other type.
    /// </summary>
    private sealed class RegisteredThenReflection : IEquivalencyShapeProvider
    {
        public static readonly RegisteredThenReflection Instance = new();

        public EquivalencyTypeShape GetShape(Type type, Type? declaredType = null) =>
            RegisteredShapeProvider.Instance.GetRegisteredShape(type) ??
            ReflectionShapeProvider.Instance.GetShape(type, declaredType);
    }
}
