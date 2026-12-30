namespace TaskBoard.Shared;

public static class Limits
{
    public const int Name = 100;
    public const int Title = 200;
    public const int Description = 10_000;
}

/// <summary>The five label colours of the reference design.</summary>
public enum LabelColor
{
    Purple,
    Amber,
    Blue,
    Pink,
    Teal,
}

/// <summary>Why a request was refused, where the client has to act on more than the message.</summary>
public static class ErrorCodes
{
    /// <summary>Someone else changed the thing first. Loading it again helps.</summary>
    public const string Stale = "stale";

    /// <summary>The antiforgery token does not belong to this session.</summary>
    public const string Antiforgery = "antiforgery";
}

public record ErrorDto(string Message, string? Code = null);

public record AntiforgeryDto(string Token);

public record UserDto(Guid Id, string Name);

public record BoardSummaryDto(Guid Id, string Name);

public record MemberDto(Guid Id, string Name, bool IsOwner);

public record LabelDto(Guid Id, string Name, LabelColor Color);

public record ChecklistItemDto(Guid? Id, string Text, bool Done);

public record CardSummaryDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    int ChecklistDone,
    int ChecklistTotal,
    int PlaceVersion);

public record ListDto(Guid Id, string Name, List<CardSummaryDto> Cards);

public record BoardDto(
    Guid Id,
    string Name,
    bool IsOwner,
    List<MemberDto> Members,
    List<LabelDto> Labels,
    List<ListDto> Lists);

/// <summary>A card as the card dialog edits it. <c>Version</c> changes when the card is edited or changes list.</summary>
public record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist,
    int Version);

public record ArchivedCardDto(Guid Id, string Title, string ListName, DateTimeOffset ArchivedAt);

public record SignInRequest(string Email, string Password);

public record NameRequest(string Name);

public record TitleRequest(string Title);

public record AddMemberRequest(string Email);

/// <summary><c>Offset</c> is -1 to move a list left and 1 to move it right.</summary>
public record MoveListRequest(int Offset);

/// <summary>A drag. The card lands before <c>BeforeCardId</c>, or at the bottom when that is null.</summary>
public record MoveCardRequest(Guid ListId, Guid? BeforeCardId, int PlaceVersion);

public record SaveCardRequest(
    int Version,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist);

public record CreateLabelRequest(string Name, LabelColor Color);
