using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

public sealed class BoardEndpoints : IApiArea
{
    public void Map(RouteGroupBuilder api)
    {
        api.MapGet("/boards", ListBoards);
        api.MapPost("/boards", CreateBoard);

        var board = api.MapBoard();
        board.MapGet("", GetBoard);
        board.MapDelete("", DeleteBoard);
    }

    private static async Task<IResult> ListBoards(ClaimsPrincipal principal, AppDbContext db)
    {
        return Results.Ok(await db.BoardsOf(principal.GetUserId())
            .OrderBy(b => b.Name).ThenBy(b => b.Id)
            .Select(b => new BoardSummaryDto(b.Id, b.Name))
            .ToListAsync());
    }

    private static async Task<IResult> CreateBoard(
        CreateBoardRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var (name, refused) = Names.Check(request.Name, CreateBoardRequest.NameMaxLength, "Board");
        if (refused is not null)
            return refused;

        var board = new Board
        {
            Name = name,
            Members = { new Membership { UserId = principal.GetUserId(), Role = BoardRole.Owner } },
        };
        board.Labels.AddRange(Label.StartingSet());
        db.Boards.Add(board);
        await db.SaveChangesAsync();

        return Results.Created($"/api/boards/{board.Id}", new BoardSummaryDto(board.Id, board.Name));
    }

    private static async Task<IResult> GetBoard(Guid boardId, HttpContext http, AppDbContext db)
    {
        var name = await db.Boards.Where(b => b.Id == boardId).Select(b => b.Name).SingleAsync();
        var members = await db.Memberships
            .Where(m => m.BoardId == boardId)
            .OrderBy(m => m.User.DisplayName).ThenBy(m => m.User.Email)
            .Select(m => new MemberDto(m.UserId, m.User.Email!, m.User.DisplayName, m.Role))
            .ToListAsync();
        var lists = await db.ListsOf(boardId)
            .Select(l => new BoardListDto(l.Id, l.Name))
            .ToListAsync();
        var cards = await db.CardsOf(boardId).ToDtos().ToListAsync();
        var labels = await db.LabelsOf(boardId)
            .Select(l => new LabelDto(l.Id, l.Name, l.Color))
            .ToListAsync();

        return Results.Ok(new BoardDto
        {
            Id = boardId,
            Name = name,
            Role = http.GetBoardRole(),
            Members = members,
            Lists = lists,
            Cards = cards,
            Labels = labels,
        });
    }

    private static async Task<IResult> DeleteBoard(Guid boardId, HttpContext http, AppDbContext db)
    {
        if (!BoardPermissions.CanDelete(http.GetBoardRole()))
            return Refuse.Forbidden("Only the Owner may delete a Board.");

        await db.Boards.Where(b => b.Id == boardId)
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.DeletedAt, DateTimeOffset.UtcNow));
        return Results.NoContent();
    }
}
