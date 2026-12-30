using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Cards;

public sealed class CardsBoardViewPart(AppDbContext database, CardReader reader) : IBoardViewPart
{
    public async Task<BoardView> AddToAsync(BoardView view, CancellationToken cancellationToken) => view with
    {
        Cards = await reader.ReadAsync(database.Cards.OfBoard(view.Id), cancellationToken),
    };
}
