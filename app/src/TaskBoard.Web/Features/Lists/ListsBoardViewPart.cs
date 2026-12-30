using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Lists;

public sealed class ListsBoardViewPart(AppDbContext database) : IBoardViewPart
{
    public async Task<BoardView> AddToAsync(BoardView view, CancellationToken cancellationToken) => view with
    {
        Lists = await database.Lists.OfBoard(view.Id)
            .Select(list => new ListView { Id = list.Id, Name = list.Name })
            .ToListAsync(cancellationToken),
    };
}
