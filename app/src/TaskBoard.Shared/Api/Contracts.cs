using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Api;

public sealed record SignInRequest(string Email, string Password);

public sealed record SessionInfo(Guid UserId, string Name, string Email);

public sealed record BoardSummary(Guid Id, string Name);

// The caller chooses the id of what is new. Sent again after a lost answer, the request then makes nothing twice.

public sealed record NewBoardRequest(Guid Id, string? Name);

public sealed record NewListRequest(Guid Id, string? Name);

public sealed record NewCardRequest(Guid Id, string? Title);

/// <summary>
/// What a card holds that its dialog can change. One save carries all of it. Equality says whether anything
/// changed, for the version and for unsaved input, so what is added here has to compare by its content.
/// </summary>
/// <param name="LabelIds">The labels on the card, in the order they show in.</param>
/// <param name="Checklist">The items in their order. One that is left out is removed from the card.</param>
/// <param name="AssigneeIds">Who is assigned, of the members of the board. They have no order.</param>
public sealed record CardContent(
    Guid ListId, string? Title, string? Description, DateOnly? DueDate,
    Guid[]? LabelIds = null, ChecklistItemContent[]? Checklist = null, Guid[]? AssigneeIds = null)
{
    /// <summary>
    /// As it is stored: the title and the items without the space around them, text where there is none,
    /// and each label and assignee once.
    /// </summary>
    public CardContent Stored() => this with
    {
        Title = Title?.Trim() ?? "",
        Description = Description ?? "",
        LabelIds = [.. (LabelIds ?? []).Distinct()],
        Checklist =
        [
            .. (Checklist ?? []).Where(item => item is not null).Select(item => item with { Text = item.Text?.Trim() ?? "" }),
        ],
        AssigneeIds = [.. (AssigneeIds ?? []).Distinct().Order()],
    };

    // Written out, because a record would compare its arrays by which object they are.
    public bool Equals(CardContent? other) =>
        other is not null
        && ListId == other.ListId
        && Title == other.Title
        && Description == other.Description
        && DueDate == other.DueDate
        && (LabelIds ?? []).SequenceEqual(other.LabelIds ?? [])
        && (Checklist ?? []).SequenceEqual(other.Checklist ?? [])
        && (AssigneeIds ?? []).Order().SequenceEqual((other.AssigneeIds ?? []).Order());

    // Equal cards have these in common, which is all that a hash code has to say.
    public override int GetHashCode() => HashCode.Combine(ListId, Title, Description, DueDate);
}

/// <summary>An item of a card's checklist. The caller chooses the id of a new one.</summary>
public sealed record ChecklistItemContent(Guid Id, string? Text, bool Done);

/// <param name="Version">The version of the card as it was read: an older one is refused.</param>
/// <param name="OfferedMemberIds">
/// The members that the sender's screen offered to assign. Only their assignments can be taken off: someone
/// who was not a member when the card was read keeps theirs. Null stands for all members.
/// </param>
public sealed record SaveCardRequest(int Version, CardContent? Content, Guid[]? OfferedMemberIds = null);

/// <summary>A card as its dialog reads it, with what can be chosen there.</summary>
/// <param name="Lists">The lists of the board, in their order.</param>
/// <param name="Labels">The labels of the board, by name.</param>
/// <param name="Members">The members of the board, the Owner first, then by name.</param>
public sealed record CardDetails(
    Guid Id, int Version, CardContent Content, ListChoice[] Lists, LabelSummary[] Labels, UserSummary[] Members);

public sealed record ListChoice(Guid Id, string Name);

/// <summary>The new name of a list or a label.</summary>
public sealed record NameRequest(string? Name);

public sealed record NewLabelRequest(Guid Id, string? Name, LabelColor? Color);

/// <summary>One step to the left (below zero) or to the right (above zero). At either end it stays.</summary>
public sealed record MoveListRequest(int Offset);

/// <summary>
/// A card dragged to a place in a list, its own or another one. The place is named by the card above it and not
/// by a number, so that it stays right when the screen shows only some of the cards.
/// </summary>
/// <param name="Version">The version of the card as it showed: an older one is refused.</param>
/// <param name="AfterCardId">The card of that list to land after, or null to land first.</param>
public sealed record MoveCardRequest(int Version, Guid ListId, Guid? AfterCardId);

/// <summary>A removed card, as the list of archived cards shows it.</summary>
/// <param name="ReturnsTo">The list that restoring puts it in, or null while the board has no list.</param>
public sealed record ArchivedCard(Guid Id, string Title, string? ReturnsTo);

/// <summary>The id of what was just made.</summary>
public sealed record CreatedResponse(Guid Id);

public sealed record AntiforgeryTokenResponse(string Token);

/// <summary>A board as its page shows it: lists and cards in their order. Nothing archived is in it.</summary>
/// <param name="Members">The Owner first, then by name.</param>
/// <param name="Labels">All labels of the board, by name, also those on no card.</param>
/// <param name="Role">The role of who asks: the page offers what it may do.</param>
public sealed record BoardDetails(
    Guid Id, string Name, BoardRole Role, UserSummary[] Members, LabelSummary[] Labels, ListSummary[] Lists);

public sealed record UserSummary(Guid UserId, string Name);

public sealed record ListSummary(Guid Id, string Name, CardSummary[] Cards);

/// <summary>A card as it shows on the board.</summary>
/// <param name="Version">What a move of the card sends.</param>
/// <param name="Description">Not on the screen: the text filter looks into it.</param>
/// <param name="Checklist">Null for a card without checklist items.</param>
/// <param name="Assignees">Only those who are members of the board.</param>
public sealed record CardSummary(
    Guid Id, int Version, string Title, string Description, LabelSummary[] Labels, DateOnly? DueDate, ChecklistProgress? Checklist,
    UserSummary[] Assignees);

public sealed record LabelSummary(Guid Id, string Name, LabelColor Color);

/// <param name="Email">The address of an existing user, in any case and with any outer space.</param>
public sealed record AddMemberRequest(string? Email);

/// <summary>The members of a board as the one who asks may see them.</summary>
/// <param name="Role">The role of who asks.</param>
/// <param name="Members">The Owner first, then by name.</param>
public sealed record BoardMembers(BoardRole Role, MemberSummary[] Members);

/// <param name="Email">
/// Tells people of one name apart. Null for who may not manage the members: they see names only.
/// </param>
public sealed record MemberSummary(Guid UserId, string Name, BoardRole Role, string? Email);
