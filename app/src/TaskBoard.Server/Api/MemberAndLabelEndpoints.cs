using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class MemberAndLabelEndpoints
{
    public static void MapMemberEndpoints(this IEndpointRouteBuilder board)
    {
        board.MapPost("/members", (Guid boardId, AddMemberRequest request, BoardAccess access, AppDbContext db,
                ILookupNormalizer normalizer) =>
            access.Change(boardId, async _ =>
            {
                var email = normalizer.NormalizeEmail(Input.Email(request.Email));
                if (await db.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == email) is not { } user)
                {
                    return Problems.NotFound("No user has this email address.");
                }

                if (await db.Memberships.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id))
                {
                    return Problems.Conflict($"{user.Name} is already a member of this board.");
                }

                db.Memberships.Add(new Membership { BoardId = boardId, UserId = user.Id });
                return Results.NoContent();
            }, ownerOnly: true));

        board.MapDelete("/members/{userId:guid}", (Guid boardId, Guid userId, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, async found =>
            {
                if (userId == found.OwnerId)
                {
                    return Problems.Conflict("The owner cannot be removed.");
                }

                db.Memberships.RemoveRange(await db.Memberships.Where(m => m.BoardId == boardId && m.UserId == userId).ToListAsync());

                // Archived cards too, so that a restored card does not bring the member back.
                var cards = await db.Cards
                    .Include(c => c.Assignees.Where(a => a.UserId == userId))
                    .Where(c => c.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId))
                    .ToListAsync();
                foreach (var card in cards)
                {
                    card.Assignees.Clear();
                    card.Version++;
                }

                return Results.NoContent();
            }, ownerOnly: true));
    }

    public static void MapLabelEndpoints(this IEndpointRouteBuilder board)
    {
        board.MapPost("/labels", (Guid boardId, CreateLabelRequest request, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, async _ =>
            {
                if (Input.Required(request.Name, Limits.Name, "A label name", out var name) is { } invalid)
                {
                    return invalid;
                }

                if (!Enum.IsDefined(request.Color))
                {
                    return Problems.Invalid("Choose one of the five label colours.");
                }

                var key = Label.KeyOf(name);
                if (await db.Labels.AnyAsync(l => l.BoardId == boardId && l.Key == key))
                {
                    return Taken(name);
                }

                var label = new Label { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, Key = key, Color = request.Color };
                db.Labels.Add(label);
                return Results.Ok(new LabelDto(label.Id, label.Name, label.Color));
            }));

        board.MapPut("/labels/{labelId:guid}", (Guid boardId, Guid labelId, NameRequest request, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, async _ =>
            {
                if (Input.Required(request.Name, Limits.Name, "A label name", out var name) is { } invalid)
                {
                    return invalid;
                }

                if (await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId) is not { } label)
                {
                    return Problems.NotFound("Label not found");
                }

                var key = Label.KeyOf(name);
                if (await db.Labels.AnyAsync(l => l.BoardId == boardId && l.Key == key && l.Id != labelId))
                {
                    return Taken(name);
                }

                (label.Name, label.Key) = (name, key);
                return Results.NoContent();
            }));
    }

    private static IResult Taken(string name) => Problems.Conflict($"This board already has a label called “{name}”.");
}
