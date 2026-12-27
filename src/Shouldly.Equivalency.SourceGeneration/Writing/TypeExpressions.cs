using Shouldly.Equivalency.SourceGeneration.Model;

namespace Shouldly.Equivalency.SourceGeneration.Writing;

/// <summary>Writes the references to types in one method, and keeps the local functions they turn out to need.</summary>
internal sealed class TypeExpressions
{
    // By what they return.
    private readonly Dictionary<string, (string Name, string Declaration)> _helpers = new(StringComparer.Ordinal);

    /// <summary>The local functions called by the expressions written so far.</summary>
    public IEnumerable<string> Helpers => _helpers.Values.Select(helper => helper.Declaration);

    public string TypeOf(TypeReference? type, string otherwise) =>
        type is null ? otherwise : TypeOf(type);

    /// <summary>An expression of a <see cref="Type"/>.</summary>
    public string TypeOf(TypeReference type) => type switch
    {
        TypeReference.Named named => $"typeof({named.Name})",
        TypeReference.ByExample { Example: var example } => $"TypeOf(static () => {Example(example)})",
        TypeReference.LookedUp lookedUp => $"global::System.Type.GetType({CSharpText.Literal(lookedUp.MetadataName)}, true)",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    public string Cast(string value, TypeReference.Writable type) => type switch
    {
        TypeReference.Named named => $"(({named.Name}){value})",
        TypeReference.ByExample { Example: var example } => $"As({value}, static () => {Example(example)})",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private string Example(TypeExample example)
    {
        switch (example)
        {
            case TypeExample.DefaultOf named:
                return $"default({named.Type})";

            case TypeExample.AnonymousObject { Properties: var properties }:
                return properties.Count == 0
                    ? "new { }"
                    : "new { " + string.Join(", ", properties.Select(property => $"{CSharpText.Identifier(property.Name)} = {Example(property.Value)}")) + " }";

            // default(T[]) and default(List<T>) can't be written of an anonymous T. A generic local function makes one
            // of the example of its T.
            case TypeExample.ArrayOf array:
                return $"{HelperFor("T0[" + new string(',', array.Rank - 1) + "]", [false])}({Example(array.Element)})";

            case TypeExample.GenericOf { Arguments: var arguments } generic:
                var parameters = string.Join(", ", arguments.Select((_, i) => "T" + i));
                var helper = HelperFor($"{generic.Definition}<{parameters}>", arguments.Select(argument => argument.MustBeAClass).ToList());
                return $"{helper}({string.Join(", ", arguments.Select(argument => Example(argument.Value)))})";

            default:
                throw new ArgumentOutOfRangeException(nameof(example));
        }
    }

    /// <param name="returnType">The type it returns, in terms of its type parameters: T0, T1 and so on.</param>
    /// <param name="mustBeAClass">For each type parameter, whether it has the <c>class</c> constraint.</param>
    private string HelperFor(string returnType, IReadOnlyList<bool> mustBeAClass)
    {
        if (!_helpers.TryGetValue(returnType, out var helper))
        {
            helper.Name = "Example" + _helpers.Count;
            var typeParameters = string.Join(", ", mustBeAClass.Select((_, i) => "T" + i));
            var parameters = string.Join(", ", mustBeAClass.Select((_, i) => $"T{i} t{i}"));
            var constraints = string.Concat(mustBeAClass.Select((isClass, i) => isClass ? $" where T{i} : class" : ""));
            helper.Declaration = $"static {returnType} {helper.Name}<{typeParameters}>({parameters}){constraints} => default;";
            _helpers.Add(returnType, helper);
        }

        return helper.Name;
    }
}
