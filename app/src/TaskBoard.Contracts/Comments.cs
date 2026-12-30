namespace TaskBoard.Contracts;

public sealed record AddCommentRequest(string Text);

/// <summary>One comment of a card, as the dialog shows it.</summary>
public sealed record CommentDto(Guid Id, string AuthorName, string Text, DateTimeOffset CreatedAt, bool CanDelete);
