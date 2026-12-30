namespace TaskBoard.Shared.Contracts;

/// <summary>"Remove card", pressed in the card dialog.</summary>
public sealed record ArchiveCardRequest
{
    /// <summary>The Card's version when the dialog opened.</summary>
    public required int Version { get; init; }
}

/// <summary>One Archived card of a Board.</summary>
/// <param name="ListName">The List it was in, which may itself have been removed since.</param>
public sealed record ArchivedCardDto(Guid Id, string Title, string ListName);
