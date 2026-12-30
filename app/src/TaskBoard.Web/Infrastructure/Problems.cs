namespace TaskBoard.Web.Infrastructure;

/// <summary>The API's failures. The message is shown to the User as it stands.</summary>
public static class Problems
{
    public static IResult Invalid(string message) => Problem(StatusCodes.Status400BadRequest, message);

    public static IResult NotSignedIn(string message) => Problem(StatusCodes.Status401Unauthorized, message);

    public static IResult OwnerOnly() => Problem(StatusCodes.Status403Forbidden, "Only the Owner of the Board can do that.");

    public static IResult NotFound() => Problem(StatusCodes.Status404NotFound, "Not found. It may have been removed.");

    /// <summary>A stale version, or a change that the current state forbids.</summary>
    public static IResult Conflict(string message) => Problem(StatusCodes.Status409Conflict, message);

    private static IResult Problem(int status, string message) => Results.Problem(detail: message, statusCode: status);
}
