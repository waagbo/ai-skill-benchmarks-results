using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Rules;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Features.Boards;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Lists;

public sealed class ListsFeature : IFeature
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<ISeedStep, ListsSeed>();
        services.AddScoped<IBoardViewPart, ListsBoardViewPart>();
    }

    public void MapEndpoints(RouteGroupBuilder api)
    {
        var lists = api.MapBoardGroup().MapGroup("/lists");
        lists.MapPost("/", AddAsync);
        lists.MapPut("/{listId:guid}", RenameAsync);
        lists.MapPost("/{listId:guid}/move", MoveAsync);
        lists.MapDelete("/{listId:guid}", RemoveAsync);
    }

    private static async Task<IResult> AddAsync(
        Guid boardId, AddListRequest request, HttpContext context, AppDbContext database,
        CancellationToken cancellationToken)
    {
        if (Names.Problem(request.Name) is { } problem)
        {
            return Problems.Invalid(problem);
        }

        BoardList list = null!;
        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            var lists = await database.Lists.OfBoard(boardId).ToListAsync(cancellationToken);
            if (UniqueNames.Refusal(request.Name, lists, "List") is { } taken)
            {
                return taken;
            }

            list = new BoardList
            {
                BoardId = boardId,
                Name = request.Name.Trim(),
                Position = lists.Count == 0 ? 0 : lists[^1].Position + 1,
            };
            database.Lists.Add(list);
            return null;
        }, cancellationToken);

        return refusal ?? Results.Created((string?)null, new ListView { Id = list.Id, Name = list.Name });
    }

    private static Task<IResult> RenameAsync(
        Guid boardId, Guid listId, RenameListRequest request, HttpContext context, AppDbContext database,
        CancellationToken cancellationToken) =>
        database.RenameAsync(
            context.BoardAccess(), database.Lists.OfBoard(boardId), listId, request.Name, "List", cancellationToken);

    private static async Task<IResult> MoveAsync(
        Guid boardId, Guid listId, MoveListRequest request, HttpContext context, AppDbContext database,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Direction))
        {
            return Problems.Invalid("A List moves left or right.");
        }

        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            var lists = await database.Lists.OfBoard(boardId).ToListAsync(cancellationToken);
            if (lists.SingleOrDefault(list => list.Id == listId) is not { } moved)
            {
                return Problems.NotFound();
            }

            var position = 0;
            foreach (var list in ListOrder.Move(lists, moved, request.Direction))
            {
                list.Position = position++;
            }

            return null;
        }, cancellationToken);

        return refusal ?? Results.NoContent();
    }

    private static async Task<IResult> RemoveAsync(
        Guid boardId, Guid listId, HttpContext context, AppDbContext database, CancellationToken cancellationToken)
    {
        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            var list = await database.Lists.OfBoard(boardId)
                .SingleOrDefaultAsync(other => other.Id == listId, cancellationToken);
            if (list is null)
            {
                return Problems.NotFound();
            }

            var cards = await database.Cards.OfBoard(boardId)
                .CountAsync(card => card.ListId == listId, cancellationToken);
            if (!ListRemoval.IsAllowed(cards))
            {
                return Problems.Conflict(ListRemoval.Refusal);
            }

            list.IsRemoved = true;
            return null;
        }, cancellationToken);

        return refusal ?? Results.NoContent();
    }
}
