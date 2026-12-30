using TaskBoard.Shared;

namespace TaskBoard.Web;

/// <summary>Every refused request answers with problem details that carry a code and a message to show.</summary>
public static class Problems
{
    public static IResult Of(int status, string code, string message) =>
        Results.Problem(
            statusCode: status,
            detail: message,
            extensions: new Dictionary<string, object?> { ["code"] = code });

    public static IResult Invalid(string message) =>
        Of(StatusCodes.Status400BadRequest, ErrorCodes.Invalid, message);
}
