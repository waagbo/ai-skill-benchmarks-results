using System.Security.Claims;
using TaskBoard.Shared;

namespace TaskBoard.Web.Features;

internal static class ApiResults
{
    public static IResult Invalid(string message) => Results.BadRequest(new ApiError(message));

    public static IResult Conflict(string message) => Results.Conflict(new ApiError(message));

    public static IResult NotFound(string message) => Results.NotFound(new ApiError(message));

    /// <summary>Trims a required, single-line value and checks its length.</summary>
    public static bool TryClean(string? value, int maxLength, out string cleaned)
    {
        cleaned = value?.Trim() ?? "";
        return cleaned.Length > 0 && cleaned.Length <= maxLength;
    }

    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
