namespace TaskBoard.Web.Features.Cards;

public static class MoveRules
{
    public const string Archived = "Someone else has removed this card.";
    public const string MovedElsewhere = "Someone else has moved this card to another list.";
    public const string ListRemoved = "Someone else has removed that list.";

    /// <summary>Why a move made on the client's picture of the board cannot be carried out, or null.</summary>
    public static string? Refusal(bool archived, Guid actualList, Guid expectedList, bool targetRemoved)
    {
        if (archived)
        {
            return Archived;
        }

        if (actualList != expectedList)
        {
            return MovedElsewhere;
        }

        return targetRemoved ? ListRemoved : null;
    }
}
