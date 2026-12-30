namespace TaskBoard.Shared.Contracts;

/// <summary>A Comment's surrounding white space is dropped before it is checked and stored.</summary>
public sealed record AddCommentRequest(string Text)
{
    public const int TextMaxLength = 5_000;
}

/// <summary>A Comment on a Card. <paramref name="WrittenAt"/> is shown in the reader's local time.</summary>
public sealed record CommentDto(Guid Id, Guid AuthorId, string AuthorName, string Text, DateTimeOffset WrittenAt);
