using System.Data.Common;

namespace TaskBoard.Server.Web;

public static class ErrorAnswers
{
    /// <summary>
    /// Turns an unhandled error into problem details that say nothing about the inside of the server:
    /// 503 when the database is the cause, 500 otherwise. The details go to the log only.
    /// </summary>
    public static IApplicationBuilder UseErrorAnswers(this IApplicationBuilder app) =>
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            StatusCodeSelector = exception => exception switch
            {
                BadHttpRequestException bad => bad.StatusCode,
                _ when IsFromDatabase(exception) => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status500InternalServerError,
            },
        });

    private static bool IsFromDatabase(Exception? exception) =>
        exception is not null && (exception is DbException or TimeoutException || IsFromDatabase(exception.InnerException));
}
