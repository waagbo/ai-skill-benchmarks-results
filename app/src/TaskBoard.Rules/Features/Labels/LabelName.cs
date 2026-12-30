namespace TaskBoard.Rules.Labels;

/// <summary>Label names are unique within a Board.</summary>
public static class LabelName
{
    /// <param name="others">The names of the Board's other Labels.</param>
    public static bool IsTaken(string name, IEnumerable<string> others) =>
        others.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);
}
