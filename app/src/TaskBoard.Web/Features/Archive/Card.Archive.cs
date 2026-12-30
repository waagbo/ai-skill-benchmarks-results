namespace TaskBoard.Web.Features.Cards;

public sealed partial class Card
{
    /// <summary>Removed from view on its Board. It keeps its List, so that it can go back there.</summary>
    public bool IsArchived { get; set; }
}
