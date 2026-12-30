using System.Net;

namespace TaskBoard.Client.State;

public static class ErrorMessages
{
    public const string Unreachable = "The server cannot be reached. Try again.";
    public const string Gone = "This is no longer available.";

    public static string For(HttpStatusCode status, string? detail) => status switch
    {
        HttpStatusCode.NotFound => Gone,
        HttpStatusCode.Forbidden => "Only the board's owner can do that.",
        HttpStatusCode.TooManyRequests => "Too many attempts. Wait a minute and try again.",
        HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Conflict when detail is not null => detail,
        _ => "Something went wrong. Try again.",
    };
}
