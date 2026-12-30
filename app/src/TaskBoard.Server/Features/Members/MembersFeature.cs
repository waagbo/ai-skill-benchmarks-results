using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Contracts.Members;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Members;

public sealed class MembersFeature : IFeature
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.Members, AddAsync);
        app.MapDelete(ApiRoutes.Member, RemoveAsync);
    }

    private static Task<IResult> AddAsync(
        Guid boardId, AddMemberRequest request,
        ClaimsPrincipal principal, AppDbContext db, UserManager<User> users, CancellationToken cancel) =>
        // One at a time per board, so that the same user is not added twice between the check and the insert.
        ChangeMembersAsync(db, boardId, principal.GetUserId(), async _ =>
        {
            var email = request.Email?.Trim();
            var user = string.IsNullOrEmpty(email) ? null : await users.FindByEmailAsync(email);
            if (user is null)
            {
                return Results.BadRequest();
            }

            if (await db.Memberships.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id, cancel))
            {
                return Results.Conflict();
            }

            db.Memberships.Add(new Membership { BoardId = boardId, UserId = user.Id });
            await db.SaveChangesAsync(cancel);
            return Results.Created(ApiRoutes.MemberById(boardId, user.Id), null);
        }, cancel);

    // Takes part in the board's order like a card save does, so that no save assigns the member as they leave.
    private static Task<IResult> RemoveAsync(
        Guid boardId, Guid userId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        ChangeMembersAsync(db, boardId, principal.GetUserId(), async ownerId =>
        {
            // The owner stays: there is no way to hand the board to someone else.
            if (userId == ownerId)
            {
                return Results.BadRequest();
            }

            var membership = await db.Memberships.SingleOrDefaultAsync(
                m => m.BoardId == boardId && m.UserId == userId, cancel);
            if (membership is null)
            {
                return Results.NotFound();
            }

            // Archived cards too. Each card that changes gets a new version, so that older saves are refused.
            var cards = await db.Lists
                .Where(list => list.BoardId == boardId)
                .SelectMany(list => list.Cards)
                .Where(card => card.Assignees.Any(a => a.UserId == userId))
                .ToListAsync(cancel);
            var cardIds = cards.Select(card => card.Id).ToList();
            db.CardAssignees.RemoveRange(await db.CardAssignees
                .Where(a => a.UserId == userId && cardIds.Contains(a.CardId))
                .ToListAsync(cancel));
            cards.ForEach(card => card.RaiseVersion());

            db.Memberships.Remove(membership);
            await db.SaveChangesAsync(cancel);
            return Results.NoContent();
        }, cancel);

    /// <summary>
    /// <see cref="BoardChanges.ChangeBoardAsync"/> for a change that only the owner may make: 403 for another
    /// member, and as ever 404 for anyone else. <paramref name="change"/> gets the owner's id.
    /// </summary>
    private static Task<IResult> ChangeMembersAsync(
        AppDbContext db, Guid boardId, Guid userId, Func<Guid, Task<IResult>> change, CancellationToken cancel) =>
        db.ChangeBoardAsync(boardId, userId, async () =>
        {
            var ownerId = await db.Boards.Where(b => b.Id == boardId).Select(b => b.OwnerId).SingleAsync(cancel);
            return BoardAccess.RefuseUnlessOwner(ownerId, userId) ?? await change(ownerId);
        }, cancel);
}
