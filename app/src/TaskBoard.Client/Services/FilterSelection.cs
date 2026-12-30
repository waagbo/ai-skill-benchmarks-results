using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>What the user is filtering on. Not stored anywhere.</summary>
public class FilterSelection
{
    public string? Text { get; set; }
    public HashSet<Guid> LabelIds { get; } = [];

    public bool Shows(CardDto card) =>
        CardFilter.Matches(card.Title, card.Description, card.LabelIds, Text, LabelIds);
}
