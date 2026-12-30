using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Labels;
using TaskBoard.Contracts.Lists;
using TaskBoard.Rules.Boards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Features.Labels;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Boards;

public sealed class BoardEndpoints : IEndpoints
{
    public void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/boards", ListAsync);
        api.MapPost("/boards", CreateAsync);
        var board = api.MapBoard();
        board.MapGet("", OpenAsync);
        board.MapDelete("", DeleteAsync).RequireBoardAccess(BoardAction.Manage);
    }

    private static async Task<List<BoardSummary>> ListAsync(ClaimsPrincipal principal, AppDbContext database, CancellationToken cancellationToken)
    {
        var userId = principal.UserId();
        return await database.Boards
            .Where(board => board.DeletedAt == null && board.Memberships.Any(membership => membership.UserId == userId))
            .OrderBy(board => board.Name).ThenBy(board => board.Id)
            .Select(board => new BoardSummary(board.Id, board.Name))
            .ToListAsync(cancellationToken);
    }

    private static async Task<IResult> CreateAsync(CreateBoardRequest request, ClaimsPrincipal principal, AppDbContext database, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? "";
        if (name.Length is 0 or > CreateBoardRequest.MaxNameLength)
        {
            return Results.Problem($"A board needs a name of at most {CreateBoardRequest.MaxNameLength} characters.", statusCode: StatusCodes.Status400BadRequest);
        }

        var board = new Board { Name = name };
        board.Memberships.Add(new Membership { UserId = principal.UserId(), Role = BoardRole.Owner });
        database.Boards.Add(board);
        database.Labels.AddRange(DefaultLabels.For(board.Id));
        await database.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/boards/{board.Id}", new BoardSummary(board.Id, board.Name));
    }

    private static async Task<IResult> DeleteAsync(Guid boardId, AppDbContext database, TimeProvider time, CancellationToken cancellationToken)
    {
        var board = await database.Boards.SingleAsync(board => board.Id == boardId, cancellationToken);
        board.DeletedAt = time.GetUtcNow();
        await database.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<BoardDetail> OpenAsync(Guid boardId, ClaimsPrincipal principal, AppDbContext database, CancellationToken cancellationToken)
    {
        var name = await database.Boards.Where(board => board.Id == boardId).Select(board => board.Name).SingleAsync(cancellationToken);
        var members = await database.Memberships
            .Where(membership => membership.BoardId == boardId)
            .OrderByDescending(membership => membership.Role).ThenBy(membership => membership.User.Name)
            .Select(membership => new BoardMember(membership.UserId, membership.User.Name, membership.User.Email!, membership.Role))
            .ToListAsync(cancellationToken);
        var userId = principal.UserId();
        var lists = await database.ListsOf(boardId).Select(list => new ListSummary(list.Id, list.Name)).ToListAsync(cancellationToken);
        return new BoardDetail(boardId, name, members.Single(member => member.UserId == userId).Role, members, lists)
        {
            Cards = await database.CardSummariesAsync(boardId, cancellationToken),
            Labels = await database.Labels.Where(label => label.BoardId == boardId).OrderBy(label => label.Name)
                .Select(label => new LabelSummary(label.Id, label.Name, label.Colour)).ToListAsync(cancellationToken),
        };
    }
}
