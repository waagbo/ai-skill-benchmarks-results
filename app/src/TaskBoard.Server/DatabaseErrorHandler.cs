using System.Data.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server;

/// <summary>Answers 503 when the database fails, so the client can say "try again".</summary>
public class DatabaseErrorHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (!IsDatabaseError(exception))
        {
            return false;
        }

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Detail = "The data could not be reached. Try again in a moment.",
            },
        });
    }

    private static bool IsDatabaseError(Exception? exception) => exception switch
    {
        null => false,
        DbException or DbUpdateException or TimeoutException => true,
        _ => IsDatabaseError(exception.InnerException),
    };
}
