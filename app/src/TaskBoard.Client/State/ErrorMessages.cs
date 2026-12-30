using System.Net;

namespace TaskBoard.Client.State;

public static class ErrorMessages
{
    public const string Unreachable = "The server cannot be reached. Try again.";
    public const string Gone = "This is no longer available.";
    public const string SignedOut = "You have been signed out.";

    public static string For(HttpStatusCode status, string? detail) => status switch
    {
        HttpStatusCode.NotFound => Gone,
        HttpStatusCode.Forbidden => "You are not allowed to do that on this board.",
        HttpStatusCode.TooManyRequests => "Too many attempts. Wait a minute and try again.",
        HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Conflict when detail is not null => detail,
        HttpStatusCode.Unauthorized => SignedOut,
        HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout => Unreachable,
        _ => "Something went wrong. Try again.",
    };
}
