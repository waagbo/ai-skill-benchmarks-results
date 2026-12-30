using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Features.Cards;

/// <summary>Reads Cards as the client gets them: what every Card has, then each feature's part.</summary>
public sealed class CardReader(IEnumerable<ICardPart> parts)
{
    public async Task<List<CardData>> ReadAsync(IQueryable<Card> cards, CancellationToken cancellationToken)
    {
        // The version first: if the Card changes while the parts are read, a save of this is refused.
        var read = await cards
            .Select(card => new CardData
            {
                Id = card.Id,
                ListId = card.ListId,
                Title = card.Title,
                Description = card.Description,
                Version = card.Version,
            })
            .ToListAsync(cancellationToken);
        foreach (var part in parts)
        {
            await part.ReadAsync(read, cancellationToken);
        }

        return read;
    }
}
