using Microsoft.AspNetCore.Diagnostics;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

/// <summary>Turns an unexpected failure into an answer the client understands, without any detail of the server.</summary>
public class FailureHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var refusal = exception switch
        {
            // In Development an unreadable request is thrown instead of answered.
            BadHttpRequestException bad => Refusals.Refuse(bad.StatusCode, "invalid", "The request could not be read."),
            _ when Database.IsUnavailable(exception) => Refusals.Refuse(StatusCodes.Status503ServiceUnavailable, "unavailable", "The server cannot reach its database."),
            _ => Refusals.Refuse(StatusCodes.Status500InternalServerError, "failed", "Something went wrong on the server."),
        };
        await refusal.ExecuteAsync(context);
        return true;
    }
}
