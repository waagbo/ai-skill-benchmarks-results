using System.Data;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Boards;

/// <summary>Reads a board as its page and its dialogs show it. The caller has checked that the user may.</summary>
public static class BoardReading
{
    public static async Task<BoardDetails> ReadAsync(AppDbContext db, BoardMember membership, CancellationToken cancel)
    {
        var boardId = membership.BoardId;

        // It takes several queries. In one snapshot a change made between them cannot show in half.
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancel);

        var name = await db.Boards.Where(b => b.Id == boardId).Select(b => b.Name).SingleAsync(cancel);

        var members = await MembersAsync(db, boardId, cancel);
        var labels = await LabelsAsync(db, boardId, cancel);

        var lists = await db.ListsOn(boardId).InOrder().Select(l => new { l.Id, l.Name }).ToListAsync(cancel);

        var cards = await db.CardsOn(boardId).InOrder()
            .Select(c => new
            {
                c.ListId,
                c.Id,
                c.Version,
                c.Title,
                c.Description,
                c.DueDate,
                Labels = c.Labels
                    .OrderBy(cardLabel => cardLabel.Position).ThenBy(cardLabel => cardLabel.LabelId)
                    .Select(cardLabel => new LabelSummary(
                        cardLabel.LabelId, cardLabel.Label.Name, cardLabel.Label.Color))
                    .ToList(),
                Ticked = c.Checklist.Where(i => i.ArchivedAt == null).Select(i => i.Done).ToList(),
                AssigneeIds = c.Assignees.Select(a => a.UserId).ToList(),
            })
            .AsSplitQuery()
            .ToListAsync(cancel);
        var cardsOf = cards.ToLookup(c => c.ListId);

        return new BoardDetails(boardId, name, membership.Role, members, labels,
        [
            .. lists.Select(l => new ListSummary(l.Id, l.Name,
            [
                .. cardsOf[l.Id].Select(c => new CardSummary(
                    c.Id,
                    c.Version,
                    c.Title,
                    c.Description,
                    [.. c.Labels],
                    c.DueDate,
                    ChecklistProgress.Of(c.Ticked),
                    // In the order of the members, and without those who no longer are one.
                    [.. members.Where(m => c.AssigneeIds.Contains(m.UserId))])),
            ])),
        ]);
    }

    /// <summary>A card of the board with what its dialog offers, or null when it is not on the board.</summary>
    public static async Task<CardDetails?> CardAsync(AppDbContext db, Guid boardId, Guid cardId, CancellationToken cancel)
    {
        // One snapshot: the list that the card is in is then among the lists.
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancel);

        var card = await db.CardsOn(boardId)
            .AsNoTracking()
            .WithParts()
            .SingleOrDefaultAsync(c => c.Id == cardId, cancel);
        if (card is null)
        {
            return null;
        }

        var lists = await db.ListsOn(boardId).InOrder().Select(l => new ListChoice(l.Id, l.Name)).ToArrayAsync(cancel);
        var labels = await LabelsAsync(db, boardId, cancel);
        var members = await MembersAsync(db, boardId, cancel);
        var content = card.Content(members.Select(m => m.UserId).ToHashSet());
        return new CardDetails(card.Id, card.Version, content, lists, labels, members);
    }

    /// <summary>The removed cards of a board, the last removed first.</summary>
    public static async Task<ArchivedCard[]> ArchivedCardsAsync(AppDbContext db, Guid boardId, CancellationToken cancel)
    {
        var lists = await db.ListsOn(boardId).InOrder().Select(l => new { l.Id, l.Name }).ToListAsync(cancel);
        var listIds = lists.Select(l => l.Id).ToList();
        var cards = await db.EverOn(boardId)
            .Where(c => c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt).ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.Title, c.ListId })
            .ToListAsync(cancel);
        return
        [
            .. cards.Select(c => new ArchivedCard(
                c.Id, c.Title, lists.FirstOrDefault(l => l.Id == Restoring.ListFor(c.ListId, listIds))?.Name)),
        ];
    }

    private static Task<LabelSummary[]> LabelsAsync(AppDbContext db, Guid boardId, CancellationToken cancel) =>
        db.Labels
            .Where(l => l.BoardId == boardId)
            .OrderBy(l => l.Name).ThenBy(l => l.Id)
            .Select(l => new LabelSummary(l.Id, l.Name, l.Color))
            .ToArrayAsync(cancel);

    private static Task<UserSummary[]> MembersAsync(AppDbContext db, Guid boardId, CancellationToken cancel) =>
        db.MembersOn(boardId)
            .Select(m => new UserSummary(m.UserId, m.User.DisplayName))
            .ToArrayAsync(cancel);
}
