using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;

namespace TaskBoard.Api.Tests.Support;

public static class CardRequests
{
    public static Task<HttpResponseMessage> AddCardAsync(this ApiSession session, Guid boardId, Guid listId, string? title) =>
        session.PostAsync($"/api/boards/{boardId}/lists/{listId}/cards", new AddCardRequest(title));

    public static Task<HttpResponseMessage> SaveCardAsync(this ApiSession session, Guid boardId, Guid cardId, SaveCardRequest card) =>
        session.PutAsync($"/api/boards/{boardId}/cards/{cardId}", card);

    public static Task<HttpResponseMessage> MoveCardAsync(this ApiSession session, Guid boardId, Guid cardId, Guid listId, Guid? before = null) =>
        session.PostAsync($"/api/boards/{boardId}/cards/{cardId}/move", new MoveCardRequest(listId, before));

    /// <summary>The Card as the Card dialog would send it back unchanged.</summary>
    public static SaveCardRequest Unchanged(this ListDto list, CardDto card) => new()
    {
        Version = card.Version,
        ListId = list.Id,
        Title = card.Title,
        Description = card.Description,
        DueDate = card.DueDate,
        LabelIds = card.LabelIds,
        Checklist = [.. card.Checklist.Select(i => new SaveChecklistItem(i.Id, i.Text, i.IsDone))],
        AssigneeIds = card.AssigneeIds,
    };

    /// <summary>Adds a Card to the List at this index of the seeded Board; returns the Board as it then is.</summary>
    public static async Task<(BoardDetails Board, ListDto List, CardDto Card)> NewCardAsync(this ApiSession session, int list = 0)
    {
        var board = await session.SeededBoardAsync();
        var response = await session.AddCardAsync(board.Id, board.Lists[list].Id, $"Card {Guid.NewGuid():N}");
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<CardDto>())!.Id;
        board = await session.SeededBoardAsync();
        return (board, board.Lists[list], board.Lists[list].Cards.Single(c => c.Id == id));
    }

    /// <summary>The Card and the List it is now in.</summary>
    public static async Task<(ListDto List, CardDto Card)> FindCardAsync(this ApiSession session, Guid boardId, Guid cardId)
    {
        var board = await session.BoardAsync(boardId);
        var list = board.Lists.Single(l => l.Cards.Any(c => c.Id == cardId));
        return (list, list.Cards.Single(c => c.Id == cardId));
    }
}
