namespace TaskBoard.Shared;

/// <summary>The <c>code</c> of a refused request. The client decides what to do by the code.</summary>
public static class ErrorCodes
{
    public const string InvalidLogin = "invalid-login";
    public const string Antiforgery = "antiforgery";
    public const string Invalid = "invalid";
    public const string BoardNotFound = "board-not-found";
    public const string NotFound = "not-found";
    public const string OwnerOnly = "owner-only";
    public const string UnknownUser = "unknown-user";
    public const string AlreadyMember = "already-member";
    public const string NotAMember = "not-a-member";
    public const string ListHasCards = "list-has-cards";
    public const string ListRemoved = "list-removed";
    public const string CardChanged = "card-changed";
    public const string CardMoved = "card-moved";
    public const string CardArchived = "card-archived";
    public const string LabelExists = "label-exists";
    public const string NotYourComment = "not-your-comment";
    public const string Viewer = "viewer";
    public const string Unavailable = "unavailable";
}
