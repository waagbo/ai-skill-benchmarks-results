using Microsoft.AspNetCore.Http.HttpResults;

namespace TaskBoard.Web;

/// <summary>Refusals whose title is shown to the user as it stands.</summary>
internal static class Problems
{
    public static ProblemHttpResult Invalid(string message) =>
        TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, title: message);

    public static ProblemHttpResult Conflict(string message) =>
        TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: message);
}
