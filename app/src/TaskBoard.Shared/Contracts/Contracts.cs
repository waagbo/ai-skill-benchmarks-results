namespace TaskBoard.Shared.Contracts;

public sealed class UserDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
}

public sealed class BoardSummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int MemberCount { get; set; }
    public int CardCount { get; set; }
}

public sealed class BoardDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid OwnerId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public List<TaskListDto> Lists { get; set; } = [];
    public List<UserDto> Members { get; set; } = [];
    public List<LabelDto> Labels { get; set; } = [];
}

public sealed class TaskListDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    public List<CardDto> Cards { get; set; } = [];
}

public sealed class CardDto
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }
    public List<LabelDto> Labels { get; set; } = [];
    public List<ChecklistItemDto> Checklist { get; set; } = [];
    public List<UserDto> Assignees { get; set; } = [];
}

public sealed class LabelDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
}

public sealed class ChecklistItemDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsDone { get; set; }
    public int Position { get; set; }
}

public sealed class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class CreateBoardRequest
{
    public string Name { get; set; } = string.Empty;
}

public sealed class CreateListRequest
{
    public string Name { get; set; } = string.Empty;
}

public sealed class UpdateListRequest
{
    public string Name { get; set; } = string.Empty;
}

public sealed class ReorderListsRequest
{
    public List<Guid> ListIds { get; set; } = [];
}

public sealed class CreateCardRequest
{
    public Guid ListId { get; set; }
    public string Title { get; set; } = string.Empty;
}

public sealed class UpdateCardRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid ListId { get; set; }
    public DateOnly? DueDate { get; set; }
    public List<Guid> LabelIds { get; set; } = [];
    public List<Guid> AssigneeIds { get; set; } = [];
    public List<ChecklistItemDto> Checklist { get; set; } = [];
}

public sealed class MoveCardRequest
{
    public Guid ListId { get; set; }
    public int Position { get; set; }
}

public sealed class AddMemberRequest
{
    public string Email { get; set; } = string.Empty;
}

public sealed class CreateLabelRequest
{
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
}

public sealed class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
}
