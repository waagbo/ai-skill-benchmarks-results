using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

/// <summary>The labels and people on a card, each kept in the order it was added.</summary>
public static class CardLinkRules
{
    /// <returns>Why the lists were refused, or null when they were applied. All or nothing.</returns>
    public static string? Apply(
        Card card,
        IReadOnlyList<Guid> labelIds,
        IReadOnlyList<Guid> assigneeIds,
        IReadOnlyCollection<Guid> boardLabels,
        IReadOnlyCollection<Guid> members)
    {
        if (labelIds.Any(id => !boardLabels.Contains(id)))
        {
            return "A label does not belong to this board. Reload and try again.";
        }

        if (assigneeIds.Any(id => !members.Contains(id)))
        {
            return "Only members of the board can be assigned to a card.";
        }

        var labels = labelIds.Distinct().ToList();
        card.Labels.RemoveAll(l => !labels.Contains(l.LabelId));
        for (var position = 0; position < labels.Count; position++)
        {
            var link = card.Labels.SingleOrDefault(l => l.LabelId == labels[position]);
            if (link is null)
            {
                link = new CardLabel { CardId = card.Id, LabelId = labels[position] };
                card.Labels.Add(link);
            }

            link.Position = position;
        }

        var people = assigneeIds.Distinct().ToList();
        card.Assignees.RemoveAll(a => !people.Contains(a.UserId));
        for (var position = 0; position < people.Count; position++)
        {
            var link = card.Assignees.SingleOrDefault(a => a.UserId == people[position]);
            if (link is null)
            {
                link = new CardAssignee { CardId = card.Id, UserId = people[position] };
                card.Assignees.Add(link);
            }

            link.Position = position;
        }

        return null;
    }
}
