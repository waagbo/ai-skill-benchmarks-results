using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Server.Features.Members;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

public static class CardEndpoints
{
    public static void MapCardEndpoints(this IEndpointRouteBuilder routes)
    {
        var board = routes.MapBoardGroup();
        board.MapPost("lists/{listId:guid}/cards", AddCard);
        board.MapGet("cards/{cardId:guid}", OpenCard);
        board.MapPut("cards/{cardId:guid}", SaveCard);
    }

    private static async Task<IResult> AddCard(Guid boardId, Guid listId, AddCardRequest request, AppDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (!await db.HoldListAsync(boardId, listId))
            return Results.NotFound();
        if (CardTitle.Error(request.Title) is { } error)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["title"] = [error] });

        var card = new Card
        {
            Id = Guid.CreateVersion7(),
            ListId = listId,
            Title = request.Title.Trim(),
            Rank = await db.BottomRankAsync(listId),
        };
        db.Add(card);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Created($"/api/boards/{boardId}/cards/{card.Id}", new CardSummary { Id = card.Id, Title = card.Title, Rank = card.Rank });
    }

    private static async Task<IResult> OpenCard(Guid boardId, Guid cardId, AppDbContext db)
    {
        if (await db.FindCardAsync(boardId, cardId) is not { IsArchived: false } card)
            return Results.NotFound();

        // The version is read before the rest, so a change in between makes the Save be refused.
        var fields = new CardFields { Version = card.Version };
        foreach (var section in CardSections.All)
            await section.ReadAsync(db, card, fields);
        return Results.Ok(fields);
    }

    private static async Task<IResult> SaveCard(Guid boardId, Guid cardId, CardFields fields, AppDbContext db)
    {
        if (await db.FindCardAsync(boardId, cardId) is not { } card)
            return Results.NotFound();
        if (CardConflicts.RefusesSave(fields.Version, card.Version, card.IsArchived))
            return Conflict();

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Before the Card is locked, see MemberData. A request can send null despite the type.
        await db.HoldMembersAsync(boardId, [.. fields.AssigneeIds ?? []]);

        // The new version is written first. That locks the Card, so of two Saves at once the second
        // waits here and is then refused, before it has changed anything else.
        card.Changed();
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict();
        }

        foreach (var section in CardSections.All)
        {
            if (await section.SaveAsync(db, boardId, card, fields) is { } error)
                return Results.ValidationProblem(new Dictionary<string, string[]> { [error.Field] = [error.Message] });
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();

        static IResult Conflict() => Results.Problem(
            statusCode: StatusCodes.Status409Conflict, title: "The card has changed since it was opened.");
    }
}
