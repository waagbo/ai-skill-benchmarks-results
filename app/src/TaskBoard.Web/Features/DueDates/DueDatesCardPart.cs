using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.Web.Features.DueDates;

public sealed class DueDatesCardPart(AppDbContext database) : ICardPart
{
    public async Task ReadAsync(IReadOnlyList<CardData> cards, CancellationToken cancellationToken)
    {
        var ids = cards.Select(card => card.Id).ToList();
        var dueDates = await database.Cards
            .Where(card => ids.Contains(card.Id) && card.DueDate != null)
            .ToDictionaryAsync(card => card.Id, card => card.DueDate, cancellationToken);
        foreach (var card in cards)
        {
            card.DueDate = dueDates.GetValueOrDefault(card.Id);
        }
    }

    // Any day will do, past or future, and none clears it.
    public Task<IResult?> SaveAsync(Guid boardId, Card card, CardData draft, CancellationToken cancellationToken)
    {
        card.DueDate = draft.DueDate;
        return Task.FromResult<IResult?>(null);
    }
}
