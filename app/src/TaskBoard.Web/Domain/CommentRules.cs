using TaskBoard.Contracts;

namespace TaskBoard.Web.Domain;

public static class CommentRules
{
    /// <summary>The comment as it is stored: plain line breaks, no space around it. Null if it is refused.</summary>
    public static string? Clean(string? input) => TextRules.Required(input?.ReplaceLineEndings("\n"), Limits.Comment);
}
