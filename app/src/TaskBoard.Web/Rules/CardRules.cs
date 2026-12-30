using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Rules;

/// <summary>What a card may be changed to, and by whom it may not be overwritten.</summary>
public static class CardRules
{
    public const string ChangedByOthers = "Someone else changed this card in the meantime, so nothing was saved.";
    public const string ArchivedByOthers = "Someone else archived this card in the meantime, so nothing was saved.";
    public const string MovedByOthers = "Someone else moved this card in the meantime, so nothing was saved.";

    /// <summary>What on the board a card can refer to.</summary>
    public sealed record BoardContents(
        IReadOnlySet<Guid> ListIds,
        IReadOnlySet<Guid> LabelIds,
        IReadOnlySet<Guid> MemberIds);

    /// <summary>
    /// Applies what the card dialog saves to the card, apart from the move to another list.
    /// On an error the card is left as it was.
    /// </summary>
    public static RuleError? Edit(Card card, UpdateCardRequest request, BoardContents board)
    {
        if (Unchanged(card, request.Version) is { } conflict)
        {
            return conflict;
        }

        if (request.MoveToListId is { } target && target != card.ListId)
        {
            // Choosing a list must not undo a move that someone else has made since.
            if (NotMoved(card, request.MoveCount) is { } moved)
            {
                return moved;
            }

            if (!board.ListIds.Contains(target))
            {
                return RuleError.Invalid("That list is not on this board.");
            }
        }

        if (TextRules.Require(request.Title, "A card title", Limits.CardTitle, out var title) is { } titleError)
        {
            return titleError;
        }

        var description = request.Description.ReplaceLineEndings("\n").Trim();
        if (description.Length > Limits.CardDescription)
        {
            return RuleError.Invalid($"A description can be at most {Limits.CardDescription} characters.");
        }

        var labelIds = request.LabelIds.Distinct().ToList();
        if (!labelIds.All(board.LabelIds.Contains))
        {
            return RuleError.Invalid("A card can only have labels of its own board.");
        }

        var assigneeIds = request.AssigneeIds.Distinct().ToList();
        if (!assigneeIds.All(board.MemberIds.Contains))
        {
            return RuleError.Invalid("Only members of the board can be assigned.");
        }

        if (Checklist(card, request.Checklist, out var checklist) is { } checklistError)
        {
            return checklistError;
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        SetLabels(card, labelIds);
        SetAssignees(card, assigneeIds);
        SetChecklist(card, checklist);
        card.Version++;
        return null;
    }

    /// <summary>The card must be on the board and as the user last saw it.</summary>
    public static RuleError? Unchanged(Card card, int version)
    {
        if (card.ArchivedAt is not null)
        {
            return RuleError.Conflict(ArchivedByOthers);
        }

        return card.Version == version ? null : RuleError.Conflict(ChangedByOthers);
    }

    /// <summary>The card must be where the user saw it for the user to move it.</summary>
    public static RuleError? NotMoved(Card card, int moveCount)
    {
        if (card.ArchivedAt is not null)
        {
            return RuleError.Conflict(ArchivedByOthers);
        }

        return card.MoveCount == moveCount ? null : RuleError.Conflict(MovedByOthers);
    }

    /// <summary>Removing a card archives it; nothing is deleted.</summary>
    public static RuleError? Archive(Card card, int version, int moveCount, DateTimeOffset now)
    {
        // Someone else was first. What this user wanted has happened.
        if (card.ArchivedAt is not null)
        {
            return null;
        }

        if ((Unchanged(card, version) ?? NotMoved(card, moveCount)) is { } conflict)
        {
            return conflict;
        }

        card.ArchivedAt = now;
        card.Version++;
        return null;
    }

    /// <summary>Brings an archived card back to the list it was in, at the end.</summary>
    public static RuleError? Restore(Card card, int positionAtEnd)
    {
        if (card.ArchivedAt is null)
        {
            return RuleError.Conflict("Someone else has already restored this card.");
        }

        card.ArchivedAt = null;
        card.Position = positionAtEnd;
        card.Version++;
        card.MoveCount++;
        return null;
    }

    /// <summary>For when someone loses access to the board.</summary>
    public static void Unassign(Card card, Guid userId)
    {
        if (card.Assignees.RemoveAll(a => a.UserId == userId) > 0)
        {
            // A dialog that is open on this card is out of date now.
            card.Version++;
        }
    }

    /// <summary>Works out the new checklist without touching the card.</summary>
    private static RuleError? Checklist(
        Card card,
        IReadOnlyList<ChecklistItemDto> requested,
        out List<(ChecklistItem? Existing, string Text, bool Done)> result)
    {
        result = [];
        if (requested.Count > Limits.ChecklistItems)
        {
            return RuleError.Invalid($"A checklist can have at most {Limits.ChecklistItems} items.");
        }

        var existing = card.Checklist.ToDictionary(i => i.Id);
        foreach (var item in requested)
        {
            if (item is null)
            {
                return RuleError.Invalid("A checklist item is missing.");
            }

            if (TextRules.Require(item.Text, "Text for every checklist item", Limits.ChecklistItemText, out var text) is { } error)
            {
                return error;
            }

            ChecklistItem? entity = null;
            if (item.Id is { } id && !existing.Remove(id, out entity))
            {
                return RuleError.Invalid("A checklist item does not belong to this card.");
            }

            result.Add((entity, text, item.Done));
        }

        return null;
    }

    private static void SetChecklist(Card card, List<(ChecklistItem? Existing, string Text, bool Done)> items)
    {
        var entities = items.Select((item, position) =>
        {
            var entity = item.Existing ?? new ChecklistItem { CardId = card.Id, Text = item.Text };
            entity.Text = item.Text;
            entity.Done = item.Done;
            entity.Position = position;
            return entity;
        }).ToList();

        card.Checklist.Clear();
        card.Checklist.AddRange(entities);
    }

    // Labels and assignees are kept in the order they were put on the card.
    private static void SetLabels(Card card, List<Guid> ids)
    {
        card.Labels.RemoveAll(l => !ids.Contains(l.LabelId));
        for (var i = 0; i < ids.Count; i++)
        {
            var existing = card.Labels.Find(l => l.LabelId == ids[i]);
            if (existing is null)
            {
                card.Labels.Add(new CardLabel { CardId = card.Id, LabelId = ids[i], Position = i });
            }
            else
            {
                existing.Position = i;
            }
        }
    }

    private static void SetAssignees(Card card, List<Guid> ids)
    {
        card.Assignees.RemoveAll(a => !ids.Contains(a.UserId));
        for (var i = 0; i < ids.Count; i++)
        {
            var existing = card.Assignees.Find(a => a.UserId == ids[i]);
            if (existing is null)
            {
                card.Assignees.Add(new CardAssignee { CardId = card.Id, UserId = ids[i], Position = i });
            }
            else
            {
                existing.Position = i;
            }
        }
    }
}
