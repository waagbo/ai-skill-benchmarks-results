using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Boards;

/// <summary>Deleting a Board, which hides it: the record is kept and there is no way back.</summary>
internal sealed class DeleteBoardEndpoints : IEndpointModule
{
    public void Map(ApiRoutes routes) => routes.Board.MapDelete("", Delete);

    private static async Task<IResult> Delete(BoardMember member, AppDbContext db)
    {
        if (!member.IsOwner)
        {
            return Results.Forbid();
        }

        await db.Boards
            .Where(b => b.Id == member.BoardId)
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.IsDeleted, true));
        return Results.NoContent();
    }
}
