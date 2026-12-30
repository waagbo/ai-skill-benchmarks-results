using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Labels;

public sealed class LabelsBoardViewPart(AppDbContext database) : IBoardViewPart
{
    public async Task<BoardView> AddToAsync(BoardView view, CancellationToken cancellationToken) => view with
    {
        Labels = await database.Labels.OfBoard(view.Id)
            .Select(label => new LabelView(label.Id, label.Name, label.Colour))
            .ToListAsync(cancellationToken),
    };
}
