using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.DueDates;

public sealed class DueDateCardPart : ICardPart
{
    public async Task SummariseAsync(AppDbContext database, Guid boardId, IReadOnlyDictionary<Guid, CardSummary> cards, CancellationToken cancellationToken)
    {
        var dueDates = await database.Cards
            .Where(card => card.DueDate != null && card.List.BoardId == boardId)
            .Select(card => new { card.Id, card.DueDate })
            .ToListAsync(cancellationToken);
        foreach (var due in dueDates)
        {
            if (cards.TryGetValue(due.Id, out var summary))
            {
                summary.DueDate = due.DueDate;
            }
        }
    }

    public Task ReadAsync(AppDbContext database, Card card, CardFields fields, CancellationToken cancellationToken)
    {
        fields.DueDate = card.DueDate;
        return Task.CompletedTask;
    }

    public Task<string?> SaveAsync(AppDbContext database, Guid boardId, Card card, CardFields fields, CancellationToken cancellationToken)
    {
        card.DueDate = fields.DueDate;
        return Task.FromResult<string?>(null);
    }
}
