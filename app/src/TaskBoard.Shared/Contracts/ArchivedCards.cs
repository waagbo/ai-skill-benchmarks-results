namespace TaskBoard.Shared.Contracts;

/// <summary>"Remove card", pressed in the card dialog.</summary>
public sealed record ArchiveCardRequest
{
    /// <summary>The Card's version when the dialog opened.</summary>
    public required int Version { get; init; }
}

/// <summary>One Archived card of a Board.</summary>
/// <param name="ListId">The List it was in, which may itself have been removed since.</param>
/// <param name="ListName">The name of that List.</param>
public sealed record ArchivedCardDto(Guid Id, string Title, Guid ListId, string ListName);
