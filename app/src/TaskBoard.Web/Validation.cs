using Microsoft.AspNetCore.Http.HttpResults;

namespace TaskBoard.Web;

public static class Validation
{
    public static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>Trims a required text and checks its length.</summary>
    public static bool TryClean(string? value, int maxLength, out string cleaned)
    {
        cleaned = value?.Trim() ?? "";
        return cleaned.Length > 0 && cleaned.Length <= maxLength;
    }
}
