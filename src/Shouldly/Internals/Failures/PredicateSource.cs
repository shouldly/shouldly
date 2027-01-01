namespace Shouldly.Internals.Failures;

/// <summary>
/// Reads the condition out of the source text of a predicate argument.
/// </summary>
static class PredicateSource
{
    private const string Header = @"^(static\s+)?(@?\w+|\([^()]*(\([^()]*\)[^()]*)*\))\s*=>\s*";

    /// <summary>
    /// The body of the lambda in <paramref name="source"/>, on one line. Null when it isn't a lambda, such as the name
    /// of a variable or of a custom assertion's parameter, which would say less than the expression itself.
    /// </summary>
    public static string? Body(string? source)
    {
        if (source is null || Regex.Match(source, Header) is not { Success: true } header)
            return null;

        return Regex.Replace(source[header.Length..], @"\s*[\r\n]\s*", " ");
    }
}
