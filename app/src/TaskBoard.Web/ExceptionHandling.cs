using Microsoft.AspNetCore.Diagnostics;
using Npgsql;
using TaskBoard.Shared;

namespace TaskBoard.Web;

/// <summary>Answers a failed request with words for the user and nothing about the insides.</summary>
public sealed class ExceptionHandling : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellation)
    {
        var result = exception switch
        {
            BadHttpRequestException bad =>
                Problems.Of(bad.StatusCode, ErrorCodes.Invalid, "The request could not be read."),
            _ when IsDatabaseAway(exception) => Problems.Of(
                StatusCodes.Status503ServiceUnavailable,
                ErrorCodes.Unavailable,
                "The server cannot reach its database. Try again in a moment."),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
        };
        await result.ExecuteAsync(context);
        return true;
    }

    /// <summary>The database is down, cut off or not answering. Entity Framework wraps these.</summary>
    private static bool IsDatabaseAway(Exception? exception) => exception switch
    {
        null => false,
        TimeoutException or NpgsqlException { IsTransient: true } => true,
        _ => IsDatabaseAway(exception.InnerException),
    };
}
