using TaskBoard.Server.Data;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

/// <summary>
/// The server side of one part of the card dialog. Opening a Card and saving it run every section of
/// <see cref="CardSections"/>.
/// </summary>
public interface ICardSection
{
    /// <summary>Puts what the Card has into <paramref name="fields"/>.</summary>
    Task ReadAsync(AppDbContext db, Card card, CardFields fields) => Task.CompletedTask;

    /// <summary>
    /// Checks <paramref name="fields"/> and applies them by changing tracked entities. It must not call
    /// <c>SaveChanges</c> or <c>ExecuteUpdate</c>/<c>ExecuteDelete</c>: the Save does that once, for all
    /// sections, after the version check.
    /// </summary>
    /// <returns>Why the Save is refused, or null.</returns>
    Task<CardError?> SaveAsync(AppDbContext db, Guid boardId, Card card, CardFields fields) =>
        Task.FromResult<CardError?>(null);
}

/// <param name="Field">The name of the field in <see cref="CardFields"/>, in camel case.</param>
public record CardError(string Field, string Message);
