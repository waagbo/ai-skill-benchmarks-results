using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Rules;

public static class LabelRules
{
    /// <summary>
    /// A label needs a name that no other label of the board has: colour must never be the only
    /// thing that tells two labels apart.
    /// </summary>
    /// <param name="renaming">The label that is being renamed, or null for a new one.</param>
    public static RuleError? Name(string name, IEnumerable<Label> boardLabels, Guid? renaming, out string cleaned)
    {
        if (TextRules.Require(name, "A label name", Limits.LabelName, out cleaned) is { } error)
        {
            return error;
        }

        var wanted = cleaned;
        return boardLabels.Any(l => l.Id != renaming && string.Equals(l.Name, wanted, StringComparison.OrdinalIgnoreCase))
            ? RuleError.Invalid($"This board already has a label called {wanted}.")
            : null;
    }

    /// <summary>The colours are those of the design; there are no custom ones.</summary>
    public static RuleError? Color(LabelColor color) =>
        Enum.IsDefined(color) ? null : RuleError.Invalid("Choose one of the label colours.");
}
