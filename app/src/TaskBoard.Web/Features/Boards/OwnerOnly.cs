using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

/// <summary>For routes behind <see cref="BoardAccess"/> that only the owner may use.</summary>
public sealed class OwnerOnly(AppDbContext db) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
        var userId = http.User.Id();

        return await db.Boards.AnyAsync(b => b.Id == boardId && b.OwnerId == userId, http.RequestAborted)
            ? await next(context)
            : Refuse.Forbidden("Only the owner of the board can do that.");
    }
}
