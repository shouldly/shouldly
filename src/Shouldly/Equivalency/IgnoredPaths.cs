namespace Shouldly.Equivalency;

/// <summary>
/// The paths among <see cref="EquivalencyOptions.MembersToIgnore"/>, as a tree of member names, so that a comparison
/// keeps its place in them as it goes down the graph, and lets go of them where no path leads any further.
/// </summary>
internal sealed class IgnoredPaths
{
    private readonly Dictionary<string, IgnoredPaths> _below = new(StringComparer.Ordinal);

    /// <summary>Whether a path ends here, so that this member is left out.</summary>
    public bool IsEnd { get; private set; }

    /// <summary>The paths of <paramref name="membersToIgnore"/>, or null when they are all plain names.</summary>
    public static IgnoredPaths? From(IEnumerable<string> membersToIgnore)
    {
        IgnoredPaths? root = null;
        foreach (var path in membersToIgnore)
        {
            if (!path.Contains('.'))
                continue;

            var place = root ??= new();
            foreach (var name in path.Split('.'))
            {
                if (!place._below.TryGetValue(name, out var next))
                    place._below[name] = next = new();
                place = next;
            }

            place.IsEnd = true;
        }

        return root;
    }

    /// <summary>The place of a member below this one, or null when no path leads to it.</summary>
    public IgnoredPaths? Below(string member) =>
        _below.TryGetValue(member, out var place) ? place : null;
}
