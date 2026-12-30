using TaskBoard.Contracts;

namespace TaskBoard.Web.Features;

/// <summary>Refusals that carry a message for the user.</summary>
public static class Refuse
{
    public static IResult Invalid(string message) => With(StatusCodes.Status400BadRequest, message);

    public static IResult Forbidden(string message) => With(StatusCodes.Status403Forbidden, message);

    public static IResult Conflict(string message) => With(StatusCodes.Status409Conflict, message);

    private static IResult With(int status, string message) => Results.Json(new ApiError(message), statusCode: status);
}

public static class Text
{
    public const int NameLength = 100;

    /// <summary>Trims, and accepts 1 to <paramref name="max"/> characters.</summary>
    public static bool TryClean(string? input, int max, out string value)
    {
        value = input?.Trim() ?? "";
        return value.Length >= 1 && value.Length <= max;
    }
}
