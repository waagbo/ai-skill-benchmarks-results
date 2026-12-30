using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class Api
{
    /// <summary>
    /// Maps the whole API. Everything requires a signed-in user except signing in itself, and everything
    /// below a board requires membership of that board.
    /// </summary>
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();

        api.MapAuth();
        api.MapBoards();

        var board = api.MapGroup("/boards/{boardId:guid}").AddEndpointFilter(RequireMembership);
        board.MapBoard();
        board.MapLists();
        board.MapCards();
        board.MapLabels();

        // Without this an unknown API address would fall through to the single page application.
        app.Map("/api/{**path}", () => Results.NotFound());
    }

    /// <summary>Answers 404 to non-members, so they cannot even learn that a board exists.</summary>
    private static async ValueTask<object?> RequireMembership(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var db = http.RequestServices.GetRequiredService<AppDbContext>();
        var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
        var userId = http.User.UserId();

        var role = await db.BoardMembers
            .Where(m => m.BoardId == boardId && m.UserId == userId)
            .Select(m => (BoardRole?)m.Role)
            .SingleOrDefaultAsync(http.RequestAborted);

        if (role is null)
        {
            return Results.NotFound();
        }

        http.Items[typeof(BoardRole)] = role.Value;
        return await next(context);
    }

    /// <summary>Filter for the few things only the owner of a board may do.</summary>
    public static async ValueTask<object?> RequireOwner(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        context.HttpContext.BoardRole() == Shared.BoardRole.Owner
            ? await next(context)
            : Results.Problem("Only the owner of the board can do this.", statusCode: StatusCodes.Status403Forbidden);

    public static BoardRole BoardRole(this HttpContext http) => (BoardRole)http.Items[typeof(BoardRole)]!;

    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static IResult Invalid(string message) =>
        Results.Problem(message, statusCode: StatusCodes.Status400BadRequest);

    public static IResult Conflict(string message) =>
        Results.Problem(message, statusCode: StatusCodes.Status409Conflict);

    /// <summary>Trims a required text field and checks its length.</summary>
    public static bool TryText(string? value, int maxLength, out string text)
    {
        text = value?.Trim() ?? "";
        return text.Length > 0 && text.Length <= maxLength;
    }

    public static IResult TextRequired(string field, int maxLength) =>
        Invalid($"{field} is required and can be at most {maxLength} characters.");
}
