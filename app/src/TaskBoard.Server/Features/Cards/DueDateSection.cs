using TaskBoard.Server.Data;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

public class DueDateSection : ICardSection
{
    public Task ReadAsync(AppDbContext db, Card card, CardFields fields)
    {
        fields.DueDate = card.DueDate;
        return Task.CompletedTask;
    }

    public Task<CardError?> SaveAsync(AppDbContext db, Guid boardId, Card card, CardFields fields)
    {
        card.DueDate = fields.DueDate;
        return Task.FromResult<CardError?>(null);
    }
}
