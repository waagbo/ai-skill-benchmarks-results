namespace TaskBoard.Shared;

public enum BoardRole { Owner, Member }

/// <summary>The label colours of the reference design. There are no custom colours.</summary>
public enum LabelColour { Purple, Amber, Blue, Pink, Teal }

public record UserDto(Guid Id, string Name, string Email);
public record MemberDto(Guid UserId, string Name, string Email, BoardRole Role);
public record LabelDto(Guid Id, string Name, LabelColour Colour);
public record ChecklistItemDto(string Text, bool Done);

public record CardDto(
    Guid Id, Guid ListId, string Title, string Description, DateOnly? DueDate, int Version,
    List<Guid> LabelIds, List<Guid> AssigneeIds, List<ChecklistItemDto> Checklist);

public record ListDto(Guid Id, string Name, List<CardDto> Cards);

public record BoardDto(
    Guid Id, string Name, BoardRole MyRole,
    List<MemberDto> Members, List<LabelDto> Labels, List<ListDto> Lists);

public record BoardSummaryDto(Guid Id, string Name, BoardRole MyRole);
public record ArchivedCardDto(Guid Id, string Title, string ListName, DateTimeOffset ArchivedAt);

public record LoginRequest(string Email, string Password);
public record NameRequest(string Name);
public record CreatedResponse(Guid Id);
public record MoveListRequest(int Offset);
public record CreateCardRequest(string Title);
public record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

/// <summary>Everything the card dialog saves at once. ListId is null when the user did not change the list.</summary>
public record UpdateCardRequest(
    int Version, string Title, string Description, DateOnly? DueDate,
    List<Guid> LabelIds, List<Guid> AssigneeIds, List<ChecklistItemDto> Checklist, Guid? ListId);

public record AddMemberRequest(string Email);
public record CreateLabelRequest(string Name, LabelColour Colour);

/// <summary>The header every changing request must carry. A page on another origin cannot set it.</summary>
public static class Api
{
    public const string AntiForgeryHeader = "X-TaskBoard";
}
