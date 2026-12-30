using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

/// <summary>Applies what was edited in the dialog to a loaded card.</summary>
public static class CardEdits
{
    public static void Archive(Card card, DateTimeOffset now)
    {
        card.ArchivedAt = now;
        card.Version++;
    }

    /// <summary>Puts the card at the bottom of its list. A removed list comes back as the last one.</summary>
    public static void Restore(Card card, CardList list, int? lastCardPosition, int lastListPosition)
    {
        if (list.RemovedAt is not null)
        {
            list.RemovedAt = null;
            list.Position = lastListPosition + 1;
        }

        card.ArchivedAt = null;
        card.Position = (lastCardPosition ?? -1) + 1;
        card.Version++;
    }

    /// <summary>Items are matched by id. Blank ones are dropped, unknown ids become new items.</summary>
    public static void ApplyChecklist(Card card, IReadOnlyList<ChecklistItemDto> edited)
    {
        var existing = card.Checklist.ToDictionary(item => item.Id);
        card.Checklist.Clear();
        foreach (var dto in edited.Where(dto => !string.IsNullOrWhiteSpace(dto.Text)))
        {
            var item = existing.Remove(dto.Id, out var known) ? known : new ChecklistItem { CardId = card.Id, Text = "" };
            item.Text = dto.Text.Trim();
            item.Done = dto.Done;
            item.Position = card.Checklist.Count;
            card.Checklist.Add(item);
        }
    }

    public static void ApplyLabels(Card card, IReadOnlyList<Guid> labels)
    {
        var existing = card.Labels.ToDictionary(link => link.LabelId);
        card.Labels.Clear();
        foreach (var id in labels.Distinct())
        {
            var link = existing.TryGetValue(id, out var known) ? known : new CardLabel { CardId = card.Id, LabelId = id };
            link.Position = card.Labels.Count;
            card.Labels.Add(link);
        }
    }

    public static void ApplyAssignees(Card card, IReadOnlyList<Guid> users)
    {
        var existing = card.Assignees.ToDictionary(link => link.UserId);
        card.Assignees.Clear();
        foreach (var id in users.Distinct())
        {
            var link = existing.TryGetValue(id, out var known) ? known : new Assignment { CardId = card.Id, UserId = id };
            link.Position = card.Assignees.Count;
            card.Assignees.Add(link);
        }
    }
}
