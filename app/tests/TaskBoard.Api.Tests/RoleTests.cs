using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

/// <summary>What each role can do on a Board, through the API.</summary>
public sealed class RoleTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private const string ViewerRefusal = "A Viewer cannot change anything on the board.";

    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    /// <summary>Takes the server's own route list, so that it also covers endpoints added later.</summary>
    [Fact]
    public async Task A_Viewer_is_refused_every_change_to_a_Board()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (viewer, browser) = await app.SignInNewUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, viewer, BoardRole.Viewer);
        var changes = app.BoardChanges();

        var wrong = new List<string>();
        foreach (var change in changes)
        {
            var response = await browser.SendAsync(change.On(board), cancel);
            var reason = response.StatusCode == HttpStatusCode.Forbidden ? await DetailAsync(response) : null;
            if (reason != ViewerRefusal)
                wrong.Add($"{change}: {(int)response.StatusCode} {reason}");
        }

        // The route list is not empty: deleting the Board is among the changes.
        Assert.Contains(("DELETE", "/api/boards/{boardId:guid}/"), changes.Select(c => (c.Method, c.Route)));
        Assert.Empty(wrong);
    }

    [Fact]
    public async Task A_Viewer_reads_the_Board_a_Card_and_the_Archived_cards()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (viewer, browser) = await app.SignInNewUserAsync();
        var tile = await owner.CreateBoardAsync();
        var list = await owner.AddListAsync(tile.Id);
        var card = await owner.AddCardAsync(tile.Id, list.Id, "Stays");
        var archived = await owner.AddCardAsync(tile.Id, list.Id, "Archived");
        (await owner.ArchiveCardAsync(tile.Id, archived)).EnsureSuccessStatusCode();
        await app.AddMemberAsync(tile.Id, viewer, BoardRole.Viewer);

        var tiles = await browser.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel);
        var board = (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;

        Assert.Equal([tile], tiles!);
        Assert.Equal(BoardRole.Viewer, board.Role);
        Assert.Equal([card], board.Cards);
        Assert.Equal(card, await browser.GetCardAsync(tile.Id, card.Id));
        Assert.Equal(["Archived"], (await browser.GetArchivedCardsAsync(tile.Id)).Select(c => c.Title));
    }

    [Fact]
    public async Task A_Viewer_of_one_Board_creates_and_changes_Boards_of_their_own()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (viewer, browser) = await app.SignInNewUserAsync();
        await app.AddMemberAsync((await owner.CreateBoardAsync()).Id, viewer, BoardRole.Viewer);

        var own = await browser.CreateBoardAsync("Mine");

        await browser.AddListAsync(own.Id);
    }

    /// <summary>Takes the server's own route list: what an Editor is refused is what is listed here.</summary>
    [Fact]
    public async Task An_Editor_is_refused_nothing_but_managing_Members_and_deleting_the_Board()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (editor, browser) = await app.SignInNewUserAsync();

        var refused = new List<string>();
        foreach (var change in app.BoardChanges())
        {
            // A new Board for each: a change that is not refused may go through.
            var board = (await owner.CreateBoardAsync()).Id;
            await app.AddMemberAsync(board, editor);
            if ((await browser.SendAsync(change.On(board), cancel)).StatusCode == HttpStatusCode.Forbidden)
                refused.Add(change.ToString());
        }

        Assert.Equal(
            [
                "DELETE /api/boards/{boardId:guid}/",
                "DELETE /api/boards/{boardId:guid}/members/{userId:guid}",
                "POST /api/boards/{boardId:guid}/members/",
                "PUT /api/boards/{boardId:guid}/members/{userId:guid}",
            ],
            refused.Order(StringComparer.Ordinal));
    }

    private async Task<string?> DetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(cancel))!.Detail;
}
