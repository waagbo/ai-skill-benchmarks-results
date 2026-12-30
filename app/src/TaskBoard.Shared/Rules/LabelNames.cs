namespace TaskBoard.Shared.Rules;

/// <summary>A Label's name is unique within its Board, ignoring case, so that colour never tells two apart alone.</summary>
public static class LabelNames
{
    /// <summary>What two names that count as the same have in common.</summary>
    public static string Normalize(string name) => name.Trim().ToUpperInvariant();

    /// <summary>Whether one of the other Labels of the Board has this name already.</summary>
    public static bool IsTaken(string name, IEnumerable<string> otherNames) =>
        otherNames.Any(other => Normalize(other) == Normalize(name));
}
