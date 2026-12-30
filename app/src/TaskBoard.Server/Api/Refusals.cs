namespace TaskBoard.Server.Api;

/// <summary>The answers that refuse a request: problem details, whose reason the page can show.</summary>
internal static class Refuse
{
    /// <summary>The request can never be made as it is.</summary>
    public static IResult BadRequest(string reason) => Problem(reason, StatusCodes.Status400BadRequest);

    /// <summary>The User may not do this.</summary>
    public static IResult Forbidden(string reason) => Problem(reason, StatusCodes.Status403Forbidden);

    /// <summary>What is stored does not allow it, perhaps since the page asking was read.</summary>
    public static IResult Conflict(string reason) => Problem(reason, StatusCodes.Status409Conflict);

    public static IResult CardOutOfDate() => Conflict("Someone else has changed this card since you opened it.");

    private static IResult Problem(string reason, int status) => Results.Problem(reason, statusCode: status);
}
