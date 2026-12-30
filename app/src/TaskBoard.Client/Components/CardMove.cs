namespace TaskBoard.Client.Components;

public sealed record CardMove(Guid CardId, Guid FromListId, Guid TargetListId, Guid? BeforeCardId, bool KeepFocus = false);

/// <summary>Asks the card with this id to take focus once it is on screen.</summary>
public sealed class FocusRequest
{
    public Guid? CardId { get; set; }

    public bool Take(Guid cardId)
    {
        if (CardId != cardId)
        {
            return false;
        }

        CardId = null;
        return true;
    }
}
