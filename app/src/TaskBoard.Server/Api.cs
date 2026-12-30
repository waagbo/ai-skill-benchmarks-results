using System.Security.Claims;
using TaskBoard.Contracts;

namespace TaskBoard.Server;

/// <summary>Helpers shared by the endpoints.</summary>
public static class Api
{
    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static IResult Invalid(string message) =>
        Results.Json(new ErrorDto(message), statusCode: StatusCodes.Status400BadRequest);

    public static IResult Conflict(string message) =>
        Results.Json(new ErrorDto(message), statusCode: StatusCodes.Status409Conflict);

    /// <summary>Trims a required text and checks its length. <paramref name="error"/> is null when the text is fine.</summary>
    public static string Required(string? value, int maxLength, string field, out IResult? error)
    {
        var text = value?.Trim() ?? "";
        error = text.Length == 0 ? Invalid($"{field} is required.")
            : text.Length > maxLength ? Invalid($"{field} can be at most {maxLength} characters.")
            : null;
        return text;
    }
}
