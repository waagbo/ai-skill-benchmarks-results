namespace TaskBoard.Server.Boards;

/// <summary>Answers that more than one route gives.</summary>
public static class Answers
{
    /// <summary>400, with the reason as the user is to read it.</summary>
    public static IResult Refusal(string reason) =>
        Results.Problem(statusCode: StatusCodes.Status400BadRequest, detail: reason);
}
