using System.Text.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Shared.Rules;

/// <summary>What the open card dialog does when the Board has been read anew.</summary>
public enum CardDialogAction
{
    /// <summary>
    /// The User's own save or removal is unanswered: the dialog stays exactly as it is, the one they sent it from.
    /// </summary>
    Wait,

    /// <summary>Nothing to say: the Card has no new version for the dialog to tell of.</summary>
    Keep,

    /// <summary>Takes the new version of the Card into its fields.</summary>
    Take,

    /// <summary>
    /// Keeps what was typed, says that someone else changed the Card and offers to load the new version. Until then
    /// the server refuses a save, which carries the old version.
    /// </summary>
    Warn,

    /// <summary>Keeps what was typed, says that the Card is no longer on the Board and offers no save.</summary>
    Gone,

    /// <summary>Becomes the Viewer's dialog, which shows the Card and changes nothing.</summary>
    ForViewer,

    /// <summary>
    /// The User is now a Viewer: keeps what was typed, to be read and copied, says why it cannot be saved and offers
    /// no save.
    /// </summary>
    KeepToCopy,
}

/// <summary>Everything the rule says the open card dialog is to do.</summary>
/// <param name="Action">Which dialog it is now, and what it says about others' changes.</param>
/// <param name="TakesNewVersion">
/// Whether its fields are to take the Card as it is now. A Viewer's dialog too, which shows the Card from them.
/// </param>
/// <param name="IsGone">Whether the Card is no longer on the Board, which either dialog says.</param>
public readonly record struct CardDialogDecision(
    CardDialogAction Action, bool TakesNewVersion = false, bool IsGone = false);

public static class CardDialogRule
{
    /// <param name="had">The Card as the dialog has it.</param>
    /// <param name="typed">The dialog's fields: what a save would send.</param>
    /// <param name="typedBeside">
    /// Whether something is typed that a save does not send: a Comment not posted, or the name of a Label. It matters
    /// for a Viewer only; a new version of the Card leaves it where it is.
    /// </param>
    /// <param name="now">The Card as it is now, or null when it is no longer on the Board.</param>
    /// <param name="role">The User's role as it is now.</param>
    /// <param name="sending">
    /// Whether the User's own save or removal is unanswered. The change may then be theirs, and if it is, the dialog
    /// closes; if the server refuses, ask again.
    /// </param>
    public static CardDialogDecision Decide(
        CardDto had, SaveCardRequest typed, bool typedBeside, CardDto? now, BoardRole role, bool sending)
    {
        if (sending)
            return new(CardDialogAction.Wait);

        var gone = now is null;
        // A Comment does not change the version, nor does a renamed Label. A lower one is from before the dialog's.
        var newer = now is not null && now.Version > had.Version;
        var inFields = IsTyped(had, typed);
        var takes = newer && !inFields;

        var action =
            !BoardPermissions.CanChange(role)
                ? typedBeside || inFields ? CardDialogAction.KeepToCopy : CardDialogAction.ForViewer
            : gone ? CardDialogAction.Gone
            : !newer ? CardDialogAction.Keep
            : takes ? CardDialogAction.Take
            : CardDialogAction.Warn;
        return new(action, takes, gone);
    }

    /// <summary>
    /// The Card with what was typed in the fields, for showing that where it can no longer be saved. A new field of a
    /// Card is carried here, or the old value is shown.
    /// </summary>
    public static CardDto AsTyped(CardDto had, SaveCardRequest typed) => had with
    {
        Title = typed.Title,
        Description = typed.Description,
        ListId = typed.ListId,
        DueDate = typed.DueDate,
        Checklist =
        [
            .. typed.Checklist.Where(item => !string.IsNullOrWhiteSpace(item.Text))
                .Select(item => new ChecklistItemDto(item.Id ?? Guid.NewGuid(), item.Text, item.Done)),
        ],
        LabelIds = [.. typed.LabelIds],
        AssigneeIds = [.. typed.AssigneeIds],
    };

    /// <summary>Whether anything in the fields that a save sends differs from the Card as the dialog has it.</summary>
    // Compared as they would be sent, so that a field added to the request counts without a change here.
    public static bool IsTyped(CardDto had, SaveCardRequest typed) =>
        JsonSerializer.Serialize(typed) != JsonSerializer.Serialize(SaveCardRequest.From(had));
}
