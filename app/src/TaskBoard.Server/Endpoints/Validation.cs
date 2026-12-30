namespace TaskBoard.Server.Endpoints;

public static class Validation
{
    /// <summary>Trims a required single-line value and checks its length.</summary>
    public static bool Required(string? value, int maxLength, string field, out string trimmed, out IResult error)
    {
        trimmed = value?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            error = Problem(field, $"{field} is required.");
            return false;
        }

        if (trimmed.Length > maxLength)
        {
            error = Problem(field, $"{field} can be at most {maxLength} characters.");
            return false;
        }

        error = null!;
        return true;
    }

    public static IResult Problem(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] }, detail: message);
}
