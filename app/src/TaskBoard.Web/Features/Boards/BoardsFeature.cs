using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Rules;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Features.Labels;
using TaskBoard.Web.Features.Users;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Boards;

public sealed class BoardsFeature : IFeature
{
    public void AddServices(IServiceCollection services) => services.AddScoped<ISeedStep, BoardsSeed>();

    public void MapEndpoints(RouteGroupBuilder api)
    {
        api.MapGet("/boards", ListMineAsync);
        api.MapPost("/boards", CreateAsync);
        var board = api.MapBoardGroup();
        board.MapGet("/", GetAsync);
        board.MapDelete("/", DeleteAsync);
    }

    private static Task<List<BoardSummary>> ListMineAsync(
        ClaimsPrincipal principal, AppDbContext database, CancellationToken cancellationToken)
    {
        var userId = principal.GetUserId();
        return database.Boards
            .Where(board => !board.IsDeleted && board.Memberships.Any(membership => membership.UserId == userId))
            .OrderBy(board => board.Name).ThenBy(board => board.Id)
            .Select(board => new BoardSummary(board.Id, board.Name))
            .ToListAsync(cancellationToken);
    }

    private static async Task<IResult> CreateAsync(
        CreateBoardRequest request, ClaimsPrincipal principal, AppDbContext database, CancellationToken cancellationToken)
    {
        if (Names.Problem(request.Name) is { } problem)
        {
            return Problems.Invalid(problem);
        }

        var board = new Board { Name = request.Name.Trim() };
        board.Memberships.Add(new Membership { UserId = principal.GetUserId(), Role = BoardRole.Owner });
        database.Boards.Add(board);
        database.Labels.AddRange(Label.StartingSet(board.Id));
        await database.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/boards/{board.Id}", new BoardSummary(board.Id, board.Name));
    }

    private static async Task<BoardView> GetAsync(
        Guid boardId, AppDbContext database, IEnumerable<IBoardViewPart> parts, CancellationToken cancellationToken)
    {
        var view = new BoardView
        {
            Id = boardId,
            Name = await database.Boards.Where(board => board.Id == boardId).Select(board => board.Name)
                .SingleAsync(cancellationToken),
            Members = await database.Memberships
                .Where(membership => membership.BoardId == boardId)
                .OrderByDescending(membership => membership.Role == BoardRole.Owner)
                .ThenBy(membership => membership.User.Name).ThenBy(membership => membership.UserId)
                .Select(membership => new BoardMember(membership.UserId, membership.User.Name, membership.Role))
                .ToListAsync(cancellationToken),
        };

        foreach (var part in parts)
        {
            view = await part.AddToAsync(view, cancellationToken);
        }

        return view;
    }

    // A Deleted board is only marked, so that a mistake destroys nothing. MapBoardGroup hides it from then on.
    private static async Task<IResult> DeleteAsync(
        Guid boardId, HttpContext context, AppDbContext database, CancellationToken cancellationToken)
    {
        if (!context.BoardAccess().Role.MayDeleteBoard())
        {
            return Problems.OwnerOnly();
        }

        await database.Boards.Where(board => board.Id == boardId)
            .ExecuteUpdateAsync(set => set.SetProperty(board => board.IsDeleted, true), cancellationToken);

        return Results.NoContent();
    }
}
