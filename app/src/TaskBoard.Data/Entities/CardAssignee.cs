namespace TaskBoard.Data.Entities;

/// <summary>A member of the card's board who is assigned to the card.</summary>
public class CardAssignee
{
    public Guid BoardId { get; set; }

    public Guid CardId { get; set; }

    public Guid UserId { get; set; }

    public Card Card { get; set; } = null!;

    public BoardMember Member { get; set; } = null!;
}
