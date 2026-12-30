namespace TaskBoard.Server.Data;

/// <summary>A row with a place in an order: a list on its board, a card in its list.</summary>
public interface IPositioned
{
    Guid Id { get; }

    int Position { get; set; }
}
