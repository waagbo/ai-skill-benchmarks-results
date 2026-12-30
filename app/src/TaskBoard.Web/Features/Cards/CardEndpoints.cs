using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Entities;
using TaskBoard.Web.Infrastructure;
using static TaskBoard.Web.Infrastructure.Refusals;

namespace TaskBoard.Web.Features.Cards;

/// <summary>Adding a Card and saving the Card dialog.</summary>
internal sealed class CardEndpoints : IEndpointModule
{
    public void Map(ApiRoutes routes)
    {
        routes.Board.MapPost("/lists/{listId:guid}/cards", Add);
        routes.Board.MapPut("/cards/{cardId:guid}", Save);
    }

    private static Task<IResult> Add(Guid listId, AddCardRequest request, BoardMember member, AppDbContext db) =>
        db.InBoardTurnAsync(member.BoardId, () => AddInTurnAsync(listId, request, member, db));

    private static Task<IResult> Save(Guid cardId, SaveCardRequest request, BoardMember member, AppDbContext db) =>
        db.InBoardTurnAsync(member.BoardId, () => SaveInTurnAsync(cardId, request, member, db));

    private static async Task<IResult> AddInTurnAsync(Guid listId, AddCardRequest request, BoardMember member, AppDbContext db)
    {
        if (!Names.TryNormalize(request.Title, Limits.CardTitle, out var title))
        {
            return InvalidTitle();
        }

        if (!await db.ListsOn(member.BoardId).AnyAsync(l => l.Id == listId))
        {
            return Results.NotFound();
        }

        var card = new Card { ListId = listId, Title = title, Position = await BottomOfAsync(db, listId) };
        db.Cards.Add(card);
        await db.SaveChangesAsync();
        return Results.Created((string?)null, new CardDto(card.Id, card.Title, card.Description, card.DueDate, card.Version, [], [], []));
    }

    private static async Task<IResult> SaveInTurnAsync(Guid cardId, SaveCardRequest request, BoardMember member, AppDbContext db)
    {
        if (!Names.TryNormalize(request.Title, Limits.CardTitle, out var title))
        {
            return InvalidTitle();
        }

        var description = request.Description ?? "";
        if (description.Length > Limits.CardDescription)
        {
            return Invalid("description", $"A description can have at most {Limits.CardDescription} characters.");
        }

        var card = await db.Cards.Include(c => c.Labels).Include(c => c.Checklist).Include(c => c.Assignees).SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == member.BoardId);
        if (card is null)
        {
            return Results.NotFound();
        }

        // Checked before anything else about the Card, so that a Card archived since it was read is "stale".
        if (card.Version != request.Version)
        {
            return Stale();
        }

        if (card.IsArchived)
        {
            return Results.NotFound();
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;

        if (!await TrySetLabelsAsync(db, card, member.BoardId, request.LabelIds))
        {
            return Invalid("labelIds", "A card can only have labels of its board.");
        }

        if (ChecklistUpdate.Apply(card, request.Checklist) is { } checklistProblem)
        {
            return Invalid("checklist", checklistProblem);
        }

        if (request.AssigneeIds is null || !await CardAssignment.TryAssignAsync(db, member.BoardId, card, request.AssigneeIds))
        {
            return Invalid("assigneeIds", "Only members of the board can be assigned.");
        }

        if (request.ListId != card.ListId)
        {
            if (!await db.ListsOn(member.BoardId).AnyAsync(l => l.Id == request.ListId))
            {
                return Invalid("listId", "That list is no longer on the board.");
            }

            card.ListId = request.ListId;
            card.Position = await BottomOfAsync(db, request.ListId);
        }

        // Any change to the Card or to what hangs off it counts; saving it as it was does not.
        if (db.ChangeTracker.HasChanges())
        {
            card.Version++;
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException e) when (e is DbUpdateConcurrencyException || e.IsUniqueViolation())
            {
                // Someone else saved between the read above and this write. A join row that both added
                // can hit its key before the version is compared.
                return Stale();
            }
        }

        return Results.NoContent();
    }

    /// <summary>
    /// Adds and removes only what differs, so that the same Labels again are no change. False, changing
    /// nothing, unless all of them are Labels of the Board.
    /// </summary>
    private static async Task<bool> TrySetLabelsAsync(AppDbContext db, Card card, Guid boardId, IReadOnlyList<Guid>? labelIds)
    {
        if (labelIds is null)
        {
            return false;
        }

        var wanted = labelIds.ToHashSet();
        var labels = await db.Labels.Where(l => l.BoardId == boardId && wanted.Contains(l.Id)).ToListAsync();
        if (labels.Count != wanted.Count)
        {
            return false;
        }

        card.Labels.RemoveAll(l => !wanted.Contains(l.Id));
        card.Labels.AddRange(labels.Except(card.Labels));
        return true;
    }

    /// <summary>The position that puts a Card after every other Card of the List.</summary>
    internal static async Task<int> BottomOfAsync(AppDbContext db, Guid listId) =>
        (await db.Cards.Where(c => c.ListId == listId).MaxAsync(c => (int?)c.Position) ?? -1) + 1;

    private static IResult InvalidTitle() => Invalid("title", $"A card needs a title of at most {Limits.CardTitle} characters.");

    private static IResult Stale() => Results.Problem(
        "The card has been changed or moved since you opened it.", statusCode: StatusCodes.Status409Conflict);
}
