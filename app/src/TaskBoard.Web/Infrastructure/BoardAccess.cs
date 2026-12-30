using System.Reflection;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Domain;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Infrastructure;

/// <summary>The signed-in User's membership of the Board named in the route.</summary>
public sealed record BoardMember(Guid BoardId, string UserId, BoardRole Role)
{
    public bool IsOwner => Role == BoardRole.Owner;

    public static ValueTask<BoardMember?> BindAsync(HttpContext context, ParameterInfo _) =>
        ValueTask.FromResult(context.Items[typeof(BoardMember)] as BoardMember);
}

/// <summary>Marks the endpoints that <see cref="BoardAccess.UseBoardAccess"/> guards.</summary>
internal sealed class MembersOnly;

public static class BoardAccess
{
    /// <summary>
    /// Answers as if the Board did not exist unless the User is a Member of it and it is not deleted.
    /// This is middleware, not an endpoint filter, so that it runs before the request body is read and
    /// before handler parameters are bound.
    /// </summary>
    public static void UseBoardAccess(this WebApplication app) => app.Use(async (http, next) =>
    {
        if (http.GetEndpoint()?.Metadata.GetMetadata<MembersOnly>() is not null)
        {
            var db = http.RequestServices.GetRequiredService<AppDbContext>();
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var userId = http.User.UserId();
            var role = await db.Memberships
                .Where(m => m.BoardId == boardId && m.UserId == userId && !m.Board.IsDeleted)
                .Select(m => (BoardRole?)m.Role)
                .SingleOrDefaultAsync(http.RequestAborted);
            if (role is null)
            {
                http.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            http.Items[typeof(BoardMember)] = new BoardMember(boardId, userId, role.Value);
        }

        await next(http);
    });
}

public static class ClaimsExtensions
{
    public static string UserId(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
