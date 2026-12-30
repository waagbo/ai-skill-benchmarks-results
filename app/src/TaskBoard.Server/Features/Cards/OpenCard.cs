using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

internal static class OpenCard
{
    /// <summary>An archived card is not on its board, so it cannot be opened: 404.</summary>
    public static async Task<IResult> HandleAsync(
        Guid boardId, Guid cardId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel)
    {
        // The parts are read by separate queries; this makes the version belong to the content read with it.
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancel);

        var card = await db.Boards.VisibleTo(principal.GetUserId())
            .Where(board => board.Id == boardId)
            .SelectMany(board => board.Lists)
            .Where(list => !list.IsRemoved)
            .SelectMany(list => list.Cards)
            .Where(card => card.Id == cardId && !card.IsArchived)
            .Select(card => new CardDetails
            {
                Id = card.Id,
                Version = card.Version,
                ListId = card.ListId,
                Title = card.Title,
                Description = card.Description,
                DueDate = card.DueDate,
                LabelIds = card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToArray(),
                AssigneeIds = card.Assignees.Select(a => a.UserId).ToArray(),
                Checklist = card.ChecklistItems
                    .Where(item => !item.IsRemoved)
                    .OrderBy(item => item.Position).ThenBy(item => item.Id)
                    .Select(item => new ChecklistItemDetails(item.Id, item.Text, item.IsTicked))
                    .ToArray(),
            })
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancel);
        return card is null ? Results.NotFound() : Results.Ok(card);
    }
}
