using Shouldly.Equivalency;

namespace Shouldly.Internals.Failures;

/// <summary>
/// An object graph should have been equivalent to another.
/// </summary>
sealed class EquivalentFailure([CallerMemberName] string name = "") : Failure(name, negated: false)
{
    protected override SlotReading? FromSlots(Slots s) =>
        s.Shape == MessageShape.Throw ? null : new(new(this, sentence => Word(sentence, s.Expected, s.Path)), s.Actual);

    private const int IndentSize = 4;

    // A longer path is shown by this many segments of its beginning and of its end.
    private const int PathEndLength = 10;

    /// <summary>
    /// The differences the comparison found.
    /// </summary>
    /// <param name="differences">The differences to show.</param>
    /// <param name="found">How many the comparison found, shown or not.</param>
    /// <param name="equalByOwnEquality">
    /// The types of values that differed member by member though their own equality calls them equal.
    /// </param>
    public FailureMessage With(IReadOnlyList<EquivalencyDifference> differences, int found, IReadOnlyList<Type>? equalByOwnEquality = null) =>
        new(this, sentence => GenerateFromDifferences(sentence, differences, found) + OwnEqualityNotes(equalByOwnEquality));

    internal static string Word(Sentence sentence, object? expectedValue, IEnumerable<string>? path) =>
        $"""
         Comparing object equivalence, at path:
         {FormatPath(sentence.Subject, path)}

         {GenerateValueMismatchBody(expectedValue, sentence.Actual)}
         """;

    private static string GenerateFromDifferences(Sentence sentence, IReadOnlyList<EquivalencyDifference> differences, int found)
    {
        if (found == 1)
        {
            return $"""
                    Comparing object equivalence, at path:
                    {FormatPath(sentence.Subject, differences[0].PathSegments)}

                    {GenerateBody(differences[0])}
                    """;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Comparing object equivalence, found {found} differences:");
        foreach (var difference in differences)
        {
            sb.AppendLine();
            sb.AppendLine("at path:");
            sb.AppendLine(FormatPath(sentence.Subject, difference.PathSegments));
            sb.AppendLine();
            sb.AppendLine(GenerateBody(difference));
        }

        var message = sb.ToString().TrimEnd();
        var omitted = found - differences.Count;
        return omitted == 0
            ? message
            : $"""
               {message}

               ... and {omitted} more {(omitted == 1 ? "difference" : "differences")} (see {nameof(ShouldlyConfiguration)}.{nameof(ShouldlyConfiguration.MaxEquivalencyDifferencesInMessages)})
               """;
    }

    private static string GenerateBody(EquivalencyDifference difference) => difference.Kind switch
    {
        EquivalencyDifferenceKind.MissingMember =>
            $"""
                 Expected a public member named
             {difference.Expected.ToStringAwesomely()}
                 but was not found on
             {difference.Detail}
             """,

        EquivalencyDifferenceKind.MissingKey =>
            $"""
                 Expected key
             {difference.Expected.ToStringAwesomely()}
                 but was not found
             """,

        EquivalencyDifferenceKind.UnexpectedKeys =>
            $"""
                 Found key(s) not present on the expectation
             {difference.Actual.ToStringAwesomely()}
             """,

        EquivalencyDifferenceKind.MissingElement =>
            $"""
                 Expected an element equivalent to
             {difference.Expected.ToStringAwesomely()}
                 but was not found
             """,

        EquivalencyDifferenceKind.VacuousComparison =>
            $"""
                 Found no public members to compare on
             {difference.Detail}
                 which would make the assertion vacuously pass; {VacuousComparisonAdvice(difference)}
             """,

        EquivalencyDifferenceKind.OpaqueType =>
            $"""
                 Cannot compare members of
             {difference.Detail}
                 because its contents are not exposed through public properties; compare a derived value or register an equality rule with ShouldlyConfiguration.UseEquality
             """,

        // The values aren't shown: a value that nests without end can have a ToString that never ends either.
        EquivalencyDifferenceKind.NestedTooDeeply =>
            $"""
                 Stopped comparing at
             {difference.Detail}
                 because the values are nested too deeply for the stack, so there may be more differences. A member that returns a new object each time can nest without end: leave it out with EquivalencyOptions.MembersToIgnore, or compare its type by its own equality with UseOwnEquality
             """,

        EquivalencyDifferenceKind.ItemsMismatch =>
            $"""
             {GenerateValueMismatchBody(difference.Expected, difference.Actual)}
                 difference
             {difference.MarkedItems}
             """,

        EquivalencyDifferenceKind.MemberAccessFailed => GenerateMemberAccessFailedBody(difference),

        // The detail of a value mismatch is what decided it, when that isn't plain from the two values.
        _ when difference.Detail is { } decidedBy =>
            $"""
             {GenerateValueMismatchBody(difference.Expected, difference.Actual)}
                 and {decidedBy}
             """,

        _ when JsonValues.DescribeDifferences(difference.Expected, difference.Actual) is { } jsonDifferences =>
            $"""
             {GenerateValueMismatchBody(difference.Expected, difference.Actual)}
                 difference
             {jsonDifferences}
             """,

        _ => GenerateValueMismatchBody(difference.Expected, difference.Actual),
    };

    // The path of the value the assertion was called on is one segment, its type.
    private static string VacuousComparisonAdvice(EquivalencyDifference difference) =>
        difference.PathSegments.Count > 1
            ? "register an equality rule for the type with UseEquality, or leave out the member that holds it with EquivalencyOptions.MembersToIgnore"
            : "assert on specific members instead";

    private static string GenerateMemberAccessFailedBody(EquivalencyDifference difference)
    {
        var expectedEx = difference.ExpectedException is { } ex ? FormatException(ex) : null;
        var actualEx = difference.ActualException is { } ax ? FormatException(ax) : null;

        if (expectedEx is not null && actualEx is not null)
        {
            // Different messages can read the same once they are escaped and their line endings are made alike.
            if (difference.ExpectedException!.Message != difference.ActualException!.Message &&
                expectedEx.NormalizeLineEndings() == actualEx.NormalizeLineEndings())
            {
                expectedEx = FormatException(difference.ExpectedException, useFallback: true);
                actualEx = FormatException(difference.ActualException, useFallback: true);
            }

            return expectedEx == actualEx
                ? $"""
                       Reading member threw on both actual and expected
                   {expectedEx}
                   """
                : $"""
                       Reading member threw on expected
                   {expectedEx}
                       and on actual
                   {actualEx}
                   """;
        }

        if (actualEx is not null)
        {
            return $"""
                        Expected value to be
                    {difference.Expected.ToStringAwesomely()}
                        but reading member threw
                    {actualEx}
                    """;
        }

        return $"""
                    Reading member on expected threw
                {expectedEx}
                    while actual was
                {difference.Actual.ToStringAwesomely()}
                """;
    }

    private static string FormatException(Exception exception, bool useFallback = false)
    {
        var typeName = TypeDisplayName.Full(exception.GetType());
        return string.IsNullOrEmpty(exception.Message)
            ? typeName
            : $"{typeName}: {exception.Message.EscapeControlCharactersInExceptionMessage(useFallback)}";
    }

    // Each note says why ShouldBe would call the values equal and how to have ShouldBeEquivalentTo agree. The rule is
    // left for the reader to register: the members may be exactly what the test means to compare.
    private static string OwnEqualityNotes(IReadOnlyList<Type>? types)
    {
        if (types is not { Count: > 0 })
            return "";

        var sb = new StringBuilder();
        foreach (var type in types)
        {
            var name = TypeDisplayName.Short(type);
            var registration = type.IsGenericType
                ? $"ShouldlyConfiguration.UseOwnEquality(typeof({TypeDisplayName.OpenGeneric(type)}))"
                : $"ShouldlyConfiguration.UseOwnEquality<{name}>()";
            sb.AppendLine();
            sb.AppendLine();
            sb.AppendLine($"    {name}'s own equality says the {name} values above are equal, but ShouldBeEquivalentTo compares their members.");
            sb.AppendLine($"    To compare {name} by its own equality, register");
            sb.Append(registration);
        }

        return sb.ToString();
    }

    private static string GenerateValueMismatchBody(object? expected, object? actual) =>
        $"""
             Expected value to be
         {expected.ToStringAwesomely()}
             but was
         {actual.ToStringAwesomely()}
         """;

    private static string FormatPath(string? subject, IEnumerable<string>? path)
    {
        var result = new StringBuilder(subject);
        if (path != null)
        {
            var segments = path.ToList();
            var omitted = segments.Count - 2 * PathEndLength;
            if (omitted > 1)
            {
                segments.RemoveRange(PathEndLength, omitted);
                segments.Insert(PathEndLength, $"... {omitted} more levels ...");
            }

            var i = 0;
            foreach (var part in segments)
            {
                result.Append(' ', i++ * IndentSize);
                result.AppendLine(part);
            }
        }

        return result.ToString().TrimEnd();
    }
}
