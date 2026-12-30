using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;

namespace TaskBoard.UnitTests;

/// <summary>Objects for the tests, built in memory.</summary>
internal static class Make
{
    public static Card Card(string title = "A card", Guid? listId = null, int position = 0) => new()
    {
        Id = Guid.NewGuid(),
        ListId = listId ?? Guid.NewGuid(),
        Title = title,
        Position = position,
        Version = 7,
        MoveCount = 3,
    };

    public static ChecklistItem Item(Card card, string text, bool done = false)
    {
        var item = new ChecklistItem { Id = Guid.NewGuid(), CardId = card.Id, Text = text, Done = done, Position = card.Checklist.Count };
        card.Checklist.Add(item);
        return item;
    }

    /// <summary>A board on which the card's list and the given things exist.</summary>
    public static CardRules.BoardContents Board(Card card, Guid[]? lists = null, Guid[]? labels = null, Guid[]? members = null) => new(
        (lists ?? []).Append(card.ListId).ToHashSet(),
        (labels ?? []).ToHashSet(),
        (members ?? []).ToHashSet());

    /// <summary>An edit that changes nothing; tests override what they are about.</summary>
    public static UpdateCardRequest Unchanged(Card card) => new(
        card.Title,
        card.Description,
        card.DueDate,
        [.. card.Labels.Select(l => l.LabelId)],
        [.. card.Assignees.Select(a => a.UserId)],
        [.. card.Checklist.Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))],
        null,
        card.Version,
        card.MoveCount);

    public static CardDto Dto(string title, string description = "", params Guid[] labels) =>
        new(Guid.NewGuid(), title, description, null, labels, [], [], Version: 0, MoveCount: 0);
}
