namespace TaskBoard.Web.Features.Cards;

public static class CardRules
{
    public const string Archived = MoveRules.Archived;
    public const string Changed = "Someone else has changed this card since you opened it.";

    public static bool AllFromBoard(IEnumerable<Guid> requested, IEnumerable<Guid> onBoard) => !requested.Except(onBoard).Any();

    /// <summary>Why a change made to the card as it was opened must not be applied, or null.</summary>
    public static string? Refusal(bool archived, int version, int openedVersion)
    {
        if (archived)
        {
            return Archived;
        }

        return version != openedVersion ? Changed : null;
    }
}
