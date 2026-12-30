using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

/// <summary>What the tests of a board do over and over: build one through the API and read it back.</summary>
internal static class BoardSteps
{
    public static async Task<Browser> SignInNewUserAsync(this TaskBoardApp app)
    {
        var browser = app.NewBrowser();
        await browser.SignInAsync(await app.NewUserAsync());
        return browser;
    }

    /// <summary>A second member of the board, signed in.</summary>
    public static async Task<Browser> JoinAsync(this TaskBoardApp app, Guid board)
    {
        var browser = app.NewBrowser();
        var email = await app.NewUserAsync();
        await browser.SignInAsync(email);
        await app.SqlAsync(
            $"""
            insert into "BoardMembers" ("BoardId", "UserId", "Role")
            select '{board}', "Id", 'Member' from "AspNetUsers" where "Email" = '{email}'
            """);
        return browser;
    }

    public static async Task<HttpResponseMessage> ChangeAsync(
        Browser user, HttpMethod method, string route, object? body = null) =>
        await user.SendAsync(method, route, body, await user.TokenAsync());

    public static async Task<string?> ReasonAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(Browser.Cancel))!.Detail;

    public static async Task<Guid> CreatedAsync(Browser user, string route, object body)
    {
        using var response = await user.PostAsync(route, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedResponse>(Browser.Cancel))!.Id;
    }

    public static Task<Guid> NewBoardAsync(Browser user) =>
        CreatedAsync(user, ApiRoutes.Boards, new NewBoardRequest(Guid.NewGuid(), "A board"));

    public static Task<Guid> NewListAsync(Browser user, Guid board, string name) =>
        CreatedAsync(user, ApiRoutes.Lists(board), new NewListRequest(Guid.NewGuid(), name));

    public static Task<Guid> NewCardAsync(Browser user, Guid board, Guid list, string title) =>
        CreatedAsync(user, ApiRoutes.Cards(board, list), new NewCardRequest(Guid.NewGuid(), title));

    /// <summary>The board as its page gets it: a line for each list, with the titles of its cards.</summary>
    public static async Task<string[]> ShownAsync(Browser user, Guid board) =>
    [
        .. (await user.ReadAsync<BoardDetails>(ApiRoutes.Board(board))).Lists
            .Select(list => $"{list.Name}: {string.Join(", ", list.Cards.Select(card => card.Title))}"),
    ];
}
