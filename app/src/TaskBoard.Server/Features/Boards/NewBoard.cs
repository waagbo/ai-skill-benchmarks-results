using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Labels;

namespace TaskBoard.Server.Features.Boards;

public static class NewBoard
{
    /// <summary>Adds a Board with its Owner and the default Labels, without saving.</summary>
    public static Board Add(AppDbContext db, string name, Guid ownerId)
    {
        var board = new Board { Id = Guid.CreateVersion7(), Name = name, OwnerId = ownerId };
        board.Members.Add(new BoardMember { UserId = ownerId });
        db.Add(board);
        db.AddDefaultLabels(board.Id);
        return board;
    }
}
