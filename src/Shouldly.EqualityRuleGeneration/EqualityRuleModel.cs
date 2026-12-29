using Shouldly.SourceGeneration.Model;

namespace Shouldly.EqualityRuleGeneration;

/// <summary>
/// What there is to generate. It holds no symbols, and is equal to another that says the same, so that the compiler can
/// skip writing the code again after an edit that doesn't change it.
/// </summary>
/// <param name="Rules">The rules to register.</param>
/// <param name="Problems">What is wrong with the items that name a type the project has, but can't be registered.</param>
/// <param name="DeclaresAttribute">Whether the project has no <c>ModuleInitializerAttribute</c>, as on .NET Framework,
/// and the file has to declare its own.</param>
internal sealed record EqualityRuleModel(
    EquatableArray<EqualityRule> Rules,
    EquatableArray<EqualityRuleProblem> Problems,
    bool DeclaresAttribute)
{
    public static readonly EqualityRuleModel Empty = new([], [], false);
}

/// <summary>A rule to register, by the names C# has for the type and the method.</summary>
/// <param name="DisplayName">The type, for a message.</param>
/// <param name="Type">The type, for code.</param>
/// <param name="Method">The method, for code.</param>
internal sealed record EqualityRule(string DisplayName, string Type, string Method);

/// <summary>Why the item for a type can't be registered.</summary>
internal sealed record EqualityRuleProblem(string Type, string Reason);
