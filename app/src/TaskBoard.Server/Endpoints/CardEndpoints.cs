using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

public static class CardEndpoints
{
    private static readonly string BadTitle = $"A card needs a title of at most {Limits.CardTitle} characters.";

    public static void MapCards(this IEndpointRouteBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}");

        board.MapPost("/lists/{listId:guid}/cards", (Guid boardId, Guid listId, CreateCardRequest request, ClaimsPrincipal user, AppDbContext db) =>
            db.ChangeBoardAsync(boardId, user, async _ =>
            {
                if (BoardChange.Name(request.Title, Limits.CardTitle) is not { } title)
                {
                    return BoardChange.Invalid(BadTitle);
                }

                if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
                {
                    return Results.NotFound();
                }

                var count = await db.Cards.CountAsync(c => c.ListId == listId);
                db.Cards.Add(new Card { ListId = listId, Title = title, Position = count });
                return Results.NoContent();
            }));

        board.MapPut("/cards/{cardId:guid}", (Guid boardId, Guid cardId, SaveCardRequest request, ClaimsPrincipal user, AppDbContext db) =>
            db.ChangeBoardAsync(boardId, user, async _ =>
            {
                var card = await db.Cards
                    .AsSplitQuery()
                    .Include(c => c.Labels)
                    .Include(c => c.Assignees)
                    .Include(c => c.Checklist)
                    .SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
                if (card is null)
                {
                    return Results.NotFound();
                }

                if (card.Version != request.Version)
                {
                    return BoardChange.Stale();
                }

                if (BoardChange.Name(request.Title, Limits.CardTitle) is not { } title)
                {
                    return BoardChange.Invalid(BadTitle);
                }

                var description = request.Description ?? "";
                if (description.Length > Limits.Description)
                {
                    return BoardChange.Invalid($"The description can have at most {Limits.Description} characters.");
                }

                var checklist = request.Checklist ?? [];
                if (checklist.Count > Limits.ChecklistItems
                    || checklist.Any(i => BoardChange.Name(i?.Text, Limits.ChecklistText) is null))
                {
                    return BoardChange.Invalid(
                        $"A checklist has at most {Limits.ChecklistItems} items of 1 to {Limits.ChecklistText} characters.");
                }

                var labelIds = (request.LabelIds ?? []).Distinct().ToList();
                var labels = await db.Labels.Where(l => l.BoardId == boardId && labelIds.Contains(l.Id)).ToListAsync();
                if (labels.Count != labelIds.Count)
                {
                    return BoardChange.Invalid("A label does not belong to this board.");
                }

                var assigneeIds = (request.AssigneeIds ?? []).Distinct().ToList();
                var assignees = await db.BoardMembers
                    .Where(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId))
                    .Select(m => m.User)
                    .ToListAsync();
                if (assignees.Count != assigneeIds.Count)
                {
                    return BoardChange.Invalid("Only members of the board can be assigned.");
                }

                if (card.ListId != request.ListId || request.Position is not null)
                {
                    if (!await MoveAsync(db, boardId, card, request.ListId, others => request.Position ?? others.Count))
                    {
                        return BoardChange.Invalid("The list does not belong to this board.");
                    }
                }

                card.Title = title;
                card.Description = description;
                card.DueDate = request.DueDate;
                card.Labels.Clear();
                card.Labels.AddRange(labels);
                card.Assignees.Clear();
                card.Assignees.AddRange(assignees);
                card.Checklist.Clear();
                card.Checklist.AddRange(checklist.Select((item, i) =>
                    new ChecklistItem { Text = item.Text.Trim(), Done = item.Done, Position = i }));
                card.Version++;
                return Results.NoContent();
            }));

        board.MapPost("/cards/{cardId:guid}/move", (Guid boardId, Guid cardId, MoveCardRequest request, ClaimsPrincipal user, AppDbContext db) =>
            db.ChangeBoardAsync(boardId, user, async _ =>
            {
                var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
                if (card is null)
                {
                    return Results.NotFound();
                }

                if (card.Version != request.Version)
                {
                    return BoardChange.Stale();
                }

                var moved = await MoveAsync(db, boardId, card, request.ListId, others =>
                {
                    var before = others.FindIndex(c => c.Id == request.BeforeCardId);
                    return before < 0 ? others.Count : before;
                });
                if (!moved)
                {
                    return BoardChange.Invalid("The list does not belong to this board.");
                }

                card.Version++;
                return Results.NoContent();
            }));

        board.MapDelete("/cards/{cardId:guid}", (Guid boardId, Guid cardId, int version, ClaimsPrincipal user, AppDbContext db, ILogger<Card> log) =>
            db.ChangeBoardAsync(boardId, user, async _ =>
            {
                var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
                if (card is null)
                {
                    return Results.NotFound();
                }

                if (card.Version != version)
                {
                    return BoardChange.Stale();
                }

                var rest = await db.Cards.Where(c => c.ListId == card.ListId && c.Id != card.Id).OrderBy(c => c.Position).ToListAsync();
                BoardChange.Renumber(rest, (c, i) => c.Position = i);
                db.Cards.Remove(card);
                log.LogInformation("User {UserId} removes card {CardId}", user.UserId(), card.Id);
                return Results.NoContent();
            }));
    }

    /// <summary>Puts the card in the list at the index chosen among the other cards of that list.</summary>
    private static async Task<bool> MoveAsync(AppDbContext db, Guid boardId, Card card, Guid listId, Func<List<Card>, int> index)
    {
        if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
        {
            return false;
        }

        var target = await db.Cards.Where(c => c.ListId == listId && c.Id != card.Id).OrderBy(c => c.Position).ToListAsync();
        if (card.ListId != listId)
        {
            var source = await db.Cards.Where(c => c.ListId == card.ListId && c.Id != card.Id).OrderBy(c => c.Position).ToListAsync();
            BoardChange.Renumber(source, (c, i) => c.Position = i);
            card.ListId = listId;
        }

        target.Insert(Math.Clamp(index(target), 0, target.Count), card);
        BoardChange.Renumber(target, (c, i) => c.Position = i);
        return true;
    }
}
