using Microsoft.AspNetCore.Http.HttpResults;
using TaskBoard.Shared;

namespace TaskBoard.Server.Features.Cards;

public static class CardConflicts
{
    public static ProblemHttpResult Problem(string message) =>
        TypedResults.Problem(message, statusCode: StatusCodes.Status409Conflict);

    /// <returns>The refusal, or null when the change may be made.</returns>
    public static ProblemHttpResult? Check(int currentVersion, int basedOnVersion, bool archived) =>
        CardRules.CheckChange(currentVersion, basedOnVersion, archived) switch
        {
            CardChange.Archived => Problem("The card has been removed from the board in the meantime."),
            CardChange.Outdated => Problem("Someone else has changed this card in the meantime."),
            _ => null,
        };

    /// <returns>The refusal, or null when the card may be restored.</returns>
    public static ProblemHttpResult? CheckRestore(int currentVersion, int basedOnVersion, bool archived) =>
        CardRules.CheckRestore(currentVersion, basedOnVersion, archived) switch
        {
            CardChange.NotArchived => Problem("The card has already been restored."),
            CardChange.Outdated => Problem("Someone else has changed this card in the meantime."),
            _ => null,
        };

    public static ProblemHttpResult ListGone() => Problem("That list has been removed in the meantime.");
}
