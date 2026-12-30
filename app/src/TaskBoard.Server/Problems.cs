using Microsoft.AspNetCore.Http.HttpResults;

namespace TaskBoard.Server;

/// <summary>The errors that the API explains, as problem details.</summary>
internal static class Problems
{
    /// <summary>400: a value that the annotations of the contract cannot check.</summary>
    public static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>409: the request does not fit what is stored now.</summary>
    public static ProblemHttpResult Conflict(string title, string detail) =>
        TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: title, detail: detail);
}
