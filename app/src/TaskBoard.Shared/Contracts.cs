namespace TaskBoard.Shared;

/// <summary>Every request that changes something must carry this header. It stops other sites from sending one.</summary>
public static class ApiHeaders
{
    public const string Client = "X-TaskBoard";
}

public static class Limits
{
    public const int Name = 100;
    public const int LabelName = 30;
    public const int CardTitle = 200;
    public const int Description = 5000;
    public const int ChecklistText = 200;
    public const int ChecklistItems = 100;
}

public enum LabelColour { Purple, Orange, Blue, Pink, Teal }

public record LoginRequest(string Email, string Password);
public record UserDto(Guid Id, string Name, string Email, int Tone);

public record BoardSummaryDto(Guid Id, string Name, bool IsOwner);
public record BoardDto(
    Guid Id, string Name, Guid OwnerId,
    IReadOnlyList<UserDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);
public record LabelDto(Guid Id, string Name, LabelColour Colour);
public record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);
public record CardDto(
    Guid Id, string Title, string Description, DateOnly? DueDate, int Version,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist);
public record ChecklistItemDto(string Text, bool Done);

public record NameRequest(string Name);
public record AddMemberRequest(string Email);
public record LabelRequest(string Name, LabelColour Colour);
public record MoveListRequest(int Index);
public record CardTitleRequest(string Title);
public record UpdateCardRequest(
    string Title, string Description, DateOnly? DueDate, Guid ListId,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version);
/// <summary>Index is the card's place in the target list, counted after the card has left its old place.</summary>
public record MoveCardRequest(Guid ListId, int Index, int Version);
public record CreatedDto(Guid Id);
