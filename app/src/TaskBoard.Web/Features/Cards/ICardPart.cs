using TaskBoard.Contracts;

namespace TaskBoard.Web.Features.Cards;

/// <summary>
/// One feature's share of a Card, registered by its <c>IFeature</c> as a scoped service: it fills and saves the
/// properties the feature added to <see cref="CardData"/>. Don't rely on the order parts run in.
/// </summary>
public interface ICardPart
{
    /// <summary>Fills the feature's properties of these Cards, all of one Board. There may be none.</summary>
    Task ReadAsync(IReadOnlyList<CardData> cards, CancellationToken cancellationToken);

    /// <summary>
    /// Takes the feature's properties from a save. Runs in the save's transaction, with the Board locked and the
    /// version checked. Check the draft (it is the client's: it may name things of other Boards, or hold nulls),
    /// change tracked entities and leave saving them to the caller. Return a failure from <c>Problems</c> to
    /// refuse the whole save (not a conflict, which tells the dialog the Card is stale), or null.
    /// </summary>
    Task<IResult?> SaveAsync(Guid boardId, Card card, CardData draft, CancellationToken cancellationToken);
}
