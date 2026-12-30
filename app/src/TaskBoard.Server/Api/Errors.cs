using Microsoft.AspNetCore.Diagnostics;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class Problems
{
    public static IResult Refuse(int status, string message, string? code = null) =>
        Results.Json(new ErrorDto(message, code), statusCode: status);

    public static IResult Invalid(string message) => Refuse(StatusCodes.Status400BadRequest, message);

    public static IResult NotFound(string message) => Refuse(StatusCodes.Status404NotFound, message);

    public static IResult Conflict(string message, string? code = null) => Refuse(StatusCodes.Status409Conflict, message, code);
}

/// <summary>Answers a failed request with a message that tells nothing about the inside of the server.</summary>
public sealed class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, message) = DatabaseStartup.IsUnavailable(exception)
            ? (StatusCodes.Status503ServiceUnavailable, "The database cannot be reached. Try again.")
            : (StatusCodes.Status500InternalServerError, "Something went wrong. Try again.");
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ErrorDto(message), cancellationToken);
        return true;
    }
}
