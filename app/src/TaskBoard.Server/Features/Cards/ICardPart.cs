using TaskBoard.Contracts.Cards;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Cards;

/// <summary>
/// One feature's share of a Card (Labels, Due date, Checklist, Assignees). Implement it in the feature's folder;
/// every implementation is found at startup. Override only what the feature needs.
/// </summary>
public interface ICardPart
{
    /// <summary>Fill the feature's properties on the Cards of a Board, keyed by Card id.</summary>
    Task SummariseAsync(AppDbContext database, Guid boardId, IReadOnlyDictionary<Guid, CardSummary> cards, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    /// <summary>Fill the feature's properties for the card dialog.</summary>
    Task ReadAsync(AppDbContext database, Card card, CardFields fields, CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Validate the feature's fields and apply them to tracked entities, without calling SaveChanges. Runs only for
    /// a Save that is not stale, holding the Board's card lock. Returns why the Save is refused (400), or null.
    /// Touch only what differs: any tracked change counts as an edit and moves the Card's version on.
    /// </summary>
    Task<string?> SaveAsync(AppDbContext database, Guid boardId, Card card, CardFields fields, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(null);
}
