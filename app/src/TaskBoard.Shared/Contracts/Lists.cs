using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Contracts;

public sealed record AddListRequest(string Name)
{
    public const int NameMaxLength = 200;
}

/// <summary>A new name, held to the same rules as <see cref="AddListRequest"/>'s.</summary>
public sealed record RenameListRequest(string Name);

/// <summary>One place to the left or right. Nothing happens to a List already at that end.</summary>
public sealed record MoveListRequest(ListDirection Direction);

/// <summary>One List of an open Board.</summary>
public sealed record BoardListDto(Guid Id, string Name);
