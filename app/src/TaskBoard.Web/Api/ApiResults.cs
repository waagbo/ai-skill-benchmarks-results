using System.Security.Claims;

namespace TaskBoard.Web.Api;

internal static class ApiResults
{
    public static IResult BadRequest(string message) => Problem(StatusCodes.Status400BadRequest, message);

    public static IResult NotFound(string message) => Problem(StatusCodes.Status404NotFound, message);

    public static IResult Conflict(string message) => Problem(StatusCodes.Status409Conflict, message);

    public static IResult Problem(int status, string message) => Results.Problem(message, statusCode: status);

    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

internal static class Input
{
    /// <summary>Trims a required, single line of text and checks its length.</summary>
    public static bool TryClean(string? value, int maxLength, out string clean)
    {
        clean = value?.Trim() ?? "";
        return clean.Length > 0 && clean.Length <= maxLength && !clean.Any(char.IsControl);
    }

    public static IResult Invalid(string what, int maxLength) =>
        ApiResults.BadRequest($"{what} is required and can be at most {maxLength} characters.");
}
