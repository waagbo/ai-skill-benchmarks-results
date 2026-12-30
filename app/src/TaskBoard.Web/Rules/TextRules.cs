namespace TaskBoard.Web.Rules;

public static class TextRules
{
    /// <summary>A required, single-line value: trimmed, not empty and not too long.</summary>
    public static RuleError? Require(string value, string what, int maxLength, out string cleaned)
    {
        cleaned = value.Trim();
        if (cleaned.Length == 0)
        {
            return RuleError.Invalid($"{what} is required.");
        }

        return cleaned.Length > maxLength
            ? RuleError.Invalid($"{what} can be at most {maxLength} characters.")
            : null;
    }
}
