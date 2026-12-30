namespace TaskBoard.Data.Entities;

/// <summary>A label on a card. Both belong to the same board.</summary>
public class CardLabel
{
    public Guid BoardId { get; set; }

    public Guid CardId { get; set; }

    public Guid LabelId { get; set; }

    /// <summary>Order on the card, ascending.</summary>
    public int Position { get; set; }

    public Card Card { get; set; } = null!;

    public Label Label { get; set; } = null!;
}
