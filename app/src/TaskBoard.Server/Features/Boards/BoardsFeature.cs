using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Labels;
using TaskBoard.Contracts.Lists;
using TaskBoard.Rules;
using TaskBoard.Server.Data;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Boards;

public sealed class BoardsFeature : IFeature
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Boards, async (ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
            await db.Boards.VisibleTo(principal.GetUserId())
                .OrderBy(board => board.Name)
                .Select(board => new BoardSummary(board.Id, board.Name))
                .ToListAsync(cancel));

        app.MapGet(ApiRoutes.Board, ReadBoardAsync);

        app.MapPost(ApiRoutes.Boards, CreateBoardAsync);
        app.MapDelete(ApiRoutes.Board, DeleteBoardAsync);
    }

    private static async Task<IResult> DeleteBoardAsync(
        Guid boardId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel)
    {
        var userId = principal.GetUserId();
        var board = await db.Boards.VisibleTo(userId).SingleOrDefaultAsync(board => board.Id == boardId, cancel);
        if (board is null)
        {
            return Results.NotFound();
        }

        if (BoardAccess.RefuseUnlessOwner(board.OwnerId, userId) is { } refusal)
        {
            return refusal;
        }

        // Marked, not removed: the board's data is kept (ADR 0001).
        board.IsDeleted = true;
        await db.SaveChangesAsync(cancel);
        return Results.NoContent();
    }

    private static async Task<IResult> CreateBoardAsync(
        CreateBoardRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel)
    {
        if (!NameRules.IsValid(request.Name))
        {
            return Results.BadRequest();
        }

        var userId = principal.GetUserId();
        var board = new Board { Name = request.Name.Trim(), OwnerId = userId };
        board.Memberships.Add(new Membership { UserId = userId });
        board.Labels.AddRange(ReferenceLabels.Create());
        db.Boards.Add(board);
        await db.SaveChangesAsync(cancel);

        return Results.Created(ApiRoutes.BoardById(board.Id), new BoardSummary(board.Id, board.Name));
    }

    private static async Task<IResult> ReadBoardAsync(
        Guid boardId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel)
    {
        // The parts are read by separate queries; this makes them all see the same moment.
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancel);

        var board = await db.Boards.VisibleTo(principal.GetUserId())
            .Where(board => board.Id == boardId)
            .Select(board => new BoardDetails(
                board.Id,
                board.Name,
                board.OwnerId,
                board.Memberships
                    .OrderBy(m => m.User.DisplayName)
                    .Select(m => new BoardMember(m.UserId, m.User.DisplayName))
                    .ToArray(),
                board.Labels
                    .OrderBy(label => label.Name)
                    .Select(label => new LabelDetails(label.Id, label.Name, label.Color))
                    .ToArray(),
                board.Lists
                    .Where(list => !list.IsRemoved)
                    .OrderBy(list => list.Position).ThenBy(list => list.Id)
                    .Select(list => new ListDetails(
                        list.Id,
                        list.Name,
                        list.Cards
                            .Where(card => !card.IsArchived)
                            .OrderBy(card => card.Position).ThenBy(card => card.Id)
                            .Select(card => new CardSummary(
                                card.Id,
                                card.Title,
                                card.Description,
                                card.DueDate,
                                card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToArray(),
                                card.Assignees.Select(a => a.UserId).ToArray(),
                                card.ChecklistItems.Count(item => !item.IsRemoved && item.IsTicked),
                                card.ChecklistItems.Count(item => !item.IsRemoved)))
                            .ToArray()))
                    .ToArray()))
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancel);
        return board is null ? Results.NotFound() : Results.Ok(board);
    }
}
