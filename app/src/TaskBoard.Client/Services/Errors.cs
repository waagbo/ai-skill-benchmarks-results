using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

public static class Errors
{
    public const string BoardNotFound = "board_not_found";

    /// <summary>The same request can succeed when sent again.</summary>
    public static bool CanRetry(ErrorDto error) => error.Code is "unavailable" or "failed";

    /// <summary>Someone else changed what is on the screen; it has to be loaded again first.</summary>
    public static bool NeedsReload(ErrorDto error) => error.Code is "card_changed" or "name_changed" or "list_removed" or "not_found";
}
