using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Labels;

public static class LabelRules
{
    public static string Normalize(string name) => name.ToUpperInvariant();

    /// <param name="renaming">The label being renamed, which may keep its name, or null for a new one.</param>
    /// <returns>Why the name is refused, or null when it is fine.</returns>
    public static string? Check(string? name, IEnumerable<Label> boardLabels, Guid? renaming)
    {
        if (TextRules.Clean(name, Limits.LabelName) is not { } cleaned)
        {
            return $"A label name has 1 to {Limits.LabelName} characters.";
        }

        var normalized = Normalize(cleaned);
        return boardLabels.Any(l => l.Id != renaming && l.NormalizedName == normalized)
            ? "This board already has a label with that name."
            : null;
    }
}
