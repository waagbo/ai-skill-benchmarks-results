namespace TaskBoard.Shared.Contracts;

public sealed record AddCommentRequest(string Text)
{
    /// <summary>Counted after surrounding blank space is trimmed, which the server does.</summary>
    public const int TextMaxLength = 2_000;
}

/// <summary>A Comment as the card dialog shows it. Those of one Card come oldest first.</summary>
public sealed record CommentDto
{
    public required Guid Id { get; init; }

    /// <summary>The User who wrote it, who need not be a Member of the Board any longer.</summary>
    public required Guid AuthorId { get; init; }

    public required string AuthorName { get; init; }

    /// <summary>Plain text, with its line breaks.</summary>
    public required string Text { get; init; }

    public required DateTimeOffset WrittenAt { get; init; }
}
