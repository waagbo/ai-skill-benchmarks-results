using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Contracts;

public sealed record CreateBoardRequest(string Name)
{
    public const int NameMaxLength = 200;
}

/// <summary>One tile of the overview.</summary>
public sealed record BoardSummaryDto(Guid Id, string Name);

/// <summary>An open Board. What it holds is one property each.</summary>
public sealed record BoardDto
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    /// <summary>The signed-in User's role on it.</summary>
    public required BoardRole Role { get; init; }

    public required IReadOnlyList<MemberDto> Members { get; init; }

    /// <summary>In their order, from left to right.</summary>
    public required IReadOnlyList<BoardListDto> Lists { get; init; }

    /// <summary>Those of one List are in their order, from top to bottom.</summary>
    public required IReadOnlyList<CardDto> Cards { get; init; }

    /// <summary>In alphabetical order.</summary>
    public required IReadOnlyList<LabelDto> Labels { get; init; }
}
