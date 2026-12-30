namespace TaskBoard.Shared;

/// <summary>The label colours of the reference design. There are no custom colours.</summary>
public enum LabelColour { Purple, Orange, Blue, Pink, Teal }

public static class Limits
{
    public const int Name = 100;
    public const int LabelName = 30;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistText = 200;
    public const int ChecklistItems = 100;
}

public static class Csrf
{
    /// <summary>Required on every state-changing request. A cross-origin page cannot send it without a CORS preflight.</summary>
    public const string Header = "X-TaskBoard";
}

public record LoginRequest(string Email, string Password);
public record UserDto(Guid Id, string Name, string Email);
public record MemberDto(Guid UserId, string Name, string Email, bool IsOwner);
public record BoardSummaryDto(Guid Id, string Name, bool IsOwner, List<MemberDto> Members);

public record LabelDto(Guid Id, string Name, LabelColour Colour);
public record ChecklistItemDto(Guid? Id, string Text, bool Done);
public record CardDto(
    Guid Id, string Title, string Description, DateOnly? DueDate, int Version,
    List<Guid> LabelIds, List<Guid> AssigneeIds, List<ChecklistItemDto> Checklist);
public record ListDto(Guid Id, string Name, List<CardDto> Cards);
public record BoardDto(
    Guid Id, string Name, bool IsOwner,
    List<MemberDto> Members, List<LabelDto> Labels, List<ListDto> Lists);
public record ArchivedCardDto(Guid Id, string Title, string ListName, DateTimeOffset ArchivedAt);

public record NameRequest(string Name);
public record MoveListRequest(int Index);
public record LabelRequest(string Name, LabelColour Colour);
public record AddMemberRequest(string Email);

/// <summary>Puts a card into a list, in front of <paramref name="BeforeCardId"/>, or last when that is null.</summary>
public record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

/// <param name="Version">The version the edit started from. A stale version is rejected.</param>
/// <param name="Move">Null when the user did not change the list or position.</param>
public record SaveCardRequest(
    int Version, string Title, string Description, DateOnly? DueDate, MoveCardRequest? Move,
    List<Guid> LabelIds, List<Guid> AssigneeIds, List<ChecklistItemDto> Checklist);
