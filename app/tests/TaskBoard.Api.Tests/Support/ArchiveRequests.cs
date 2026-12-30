using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Lists;

namespace TaskBoard.Api.Tests.Support;

public static class ArchiveRequests
{
    public static Task<HttpResponseMessage> ArchiveCardAsync(this ApiSession session, Guid boardId, Guid cardId) =>
        session.DeleteAsync($"/api/boards/{boardId}/cards/{cardId}");

    public static Task<List<ArchivedCardDto>> ArchivedCardsAsync(this ApiSession session, Guid boardId) =>
        session.GetAsync<List<ArchivedCardDto>>($"/api/boards/{boardId}/archived-cards");

    public static Task<HttpResponseMessage> RestoreCardAsync(this ApiSession session, Guid boardId, Guid cardId, Guid? listId = null) =>
        session.PostAsync($"/api/boards/{boardId}/cards/{cardId}/restore", new RestoreCardRequest(listId));

    /// <summary>A new Board with one List holding one Card, so that a test can remove the List.</summary>
    public static async Task<(BoardDetails Board, ListDto List, CardDto Card)> ListWithOneCardAsync(this ApiSession session)
    {
        var board = await session.CreateBoardAsync($"Board {Guid.NewGuid():N}");
        (await session.PostAsync($"/api/boards/{board.Id}/lists", new ListNameRequest("Only"))).EnsureSuccessStatusCode();
        var list = (await session.BoardAsync(board.Id)).Lists.Single();
        (await session.AddCardAsync(board.Id, list.Id, "Kept")).EnsureSuccessStatusCode();
        board = await session.BoardAsync(board.Id);
        return (board, board.Lists[0], board.Lists[0].Cards[0]);
    }
}
