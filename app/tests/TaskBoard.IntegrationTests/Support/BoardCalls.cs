using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;

namespace TaskBoard.IntegrationTests.Support;

/// <summary>The calls that tests of several features make about boards, lists and cards.</summary>
public static class BoardCalls
{
    /// <summary>Cancelled when the running test is.</summary>
    public static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public static async Task AssertStatusAsync(HttpStatusCode expected, Task<HttpResponseMessage> request)
    {
        using var response = await request;
        Assert.Equal(expected, response.StatusCode);
    }

    public static async Task<Guid> SeededBoardIdAsync(this Browser user) =>
        (await user.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards))!.Single(b => b.Name == "Website relaunch").Id;

    public static async Task<BoardDetails> ReadBoardAsync(this Browser user, Guid boardId) =>
        (await user.GetJsonAsync<BoardDetails>(ApiRoutes.BoardById(boardId)))!;

    public static async Task<BoardDetails> ReadSeededBoardAsync(this Browser user) =>
        await user.ReadBoardAsync(await user.SeededBoardIdAsync());

    public static async Task<BoardSummary> CreateBoardAsync(this Browser owner, string name)
    {
        using var response = await owner.PostAsync(ApiRoutes.Boards, new CreateBoardRequest(name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!;
    }

    /// <summary>A new board with no lists, returned by its id.</summary>
    public static async Task<Guid> NewBoardAsync(this Browser owner, string name = "A board of its own") =>
        (await owner.CreateBoardAsync(name)).Id;

    /// <summary>
    /// A new list at the right of the board, with a card for each word of <paramref name="titles"/>. Without a
    /// <paramref name="name"/> it gets one that no other list has.
    /// </summary>
    public static async Task<ListDetails> AddListAsync(
        this Browser member, Guid boardId, string? name = null, string titles = "")
    {
        using var added = await member.PostAsync(
            ApiRoutes.ListsOf(boardId), new AddListRequest(name ?? Guid.NewGuid().ToString("N")));
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var listId = (await added.Content.ReadFromJsonAsync<ListDetails>(Cancel))!.Id;
        foreach (var title in titles.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            await member.AddCardAsync(boardId, listId, title);
        }

        return (await member.ReadBoardAsync(boardId)).Lists.Single(list => list.Id == listId);
    }

    /// <summary>Adds a card to the list and returns its id.</summary>
    public static async Task<Guid> AddCardAsync(this Browser member, Guid boardId, Guid listId, string title)
    {
        using var response = await member.PostAsync(ApiRoutes.CardsOfBoard(boardId), new AddCardRequest(listId, title));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Guid.Parse(response.Headers.Location!.OriginalString.Split('/')[^1]);
    }

    /// <summary>Adds a card to a list of the seeded board, and returns the board with it and the opened card.</summary>
    public static async Task<(BoardDetails Board, CardDetails Card)> AddCardToSeededBoardAsync(
        this Browser member, string title, string list = "Backlog")
    {
        var boardId = await member.SeededBoardIdAsync();
        var listId = (await member.ReadBoardAsync(boardId)).Lists.Single(other => other.Name == list).Id;
        var cardId = await member.AddCardAsync(boardId, listId, title);
        return (await member.ReadBoardAsync(boardId), await member.OpenAsync(boardId, cardId));
    }

    public static async Task<CardDetails> OpenAsync(this Browser member, Guid boardId, Guid cardId) =>
        (await member.GetJsonAsync<CardDetails>(ApiRoutes.CardById(boardId, cardId)))!;

    public static Task<HttpResponseMessage> SaveAsync(
        this Browser member, Guid boardId, Guid cardId, SaveCardRequest request) =>
        member.SendAsync(HttpMethod.Put, ApiRoutes.CardById(boardId, cardId), request);
}
