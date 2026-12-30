namespace TaskBoard.Server.Boards;

public static class Validation
{
    public static IResult Invalid(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>Trims a required piece of text and checks its length.</summary>
    /// <returns>Null when the value is valid, otherwise the answer to send.</returns>
    public static IResult? CheckText(string? value, int maxLength, string field, string what, out string trimmed)
    {
        trimmed = value?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            return Invalid(field, $"Enter {what}.");
        }

        // PostgreSQL cannot store a null character.
        if (trimmed.Length > maxLength || trimmed.Contains('\0'))
        {
            return Invalid(field, $"Use at most {maxLength} characters for {what}.");
        }

        return null;
    }
}
