using TaskBoard.Server.Data;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

/// <summary>Title and description.</summary>
public class TextSection : ICardSection
{
    public Task ReadAsync(AppDbContext db, Card card, CardFields fields)
    {
        (fields.Title, fields.Description) = (card.Title, card.Description);
        return Task.CompletedTask;
    }

    public Task<CardError?> SaveAsync(AppDbContext db, Guid boardId, Card card, CardFields fields)
    {
        if (CardTitle.Error(fields.Title) is { } titleError)
            return Task.FromResult<CardError?>(new("title", titleError));
        if (CardDescription.Error(fields.Description) is { } descriptionError)
            return Task.FromResult<CardError?>(new("description", descriptionError));

        (card.Title, card.Description) = (fields.Title.Trim(), fields.Description ?? "");
        return Task.FromResult<CardError?>(null);
    }
}
