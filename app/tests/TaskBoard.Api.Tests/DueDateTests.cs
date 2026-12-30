using System.Net;
using System.Net.Http.Json;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class DueDateTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Member_sets_and_changes_a_Due_date_and_the_version_goes_up_each_time()
    {
        var (browser, board, card) = await NewCardAsync();
        Assert.Null(card.DueDate);

        var set = await SaveAsync(browser, board, card with { DueDate = new DateOnly(2026, 12, 30) });
        var changed = await SaveAsync(browser, board, set with { DueDate = new DateOnly(2027, 1, 11) });

        Assert.Equal(new DateOnly(2026, 12, 30), set.DueDate);
        Assert.True(set.Version > card.Version);
        Assert.Equal(new DateOnly(2027, 1, 11), changed.DueDate);
        Assert.True(changed.Version > set.Version);
        Assert.Equal([changed], await browser.GetCardsAsync(board, card.ListId));
    }

    [Fact]
    public async Task A_Member_clears_a_Due_date_and_the_version_goes_up()
    {
        var (browser, board, card) = await NewCardAsync();
        var set = await SaveAsync(browser, board, card with { DueDate = new DateOnly(2026, 12, 30) });

        var cleared = await SaveAsync(browser, board, set with { DueDate = null });

        Assert.Null(cleared.DueDate);
        Assert.True(cleared.Version > set.Version);
    }

    [Fact]
    public async Task A_Due_date_goes_over_the_wire_as_a_calendar_day_without_a_time_or_time_zone()
    {
        var (browser, board, card) = await NewCardAsync();
        await SaveAsync(browser, board, card with { DueDate = new DateOnly(2026, 12, 30) });

        var json = await browser.GetStringAsync($"/api/boards/{board}/cards/{card.Id}", cancel);

        Assert.Contains("\"dueDate\":\"2026-12-30\"", json);
    }

    [Fact]
    public async Task A_save_that_leaves_the_Due_date_out_is_refused_rather_than_clearing_it()
    {
        var (browser, board, card) = await NewCardAsync();
        var set = await SaveAsync(browser, board, card with { DueDate = new DateOnly(2026, 12, 30) });

        var response = await browser.PutAsJsonAsync(
            $"/api/boards/{board}/cards/{card.Id}",
            new { set.Version, set.Title, set.Description, set.ListId, set.Checklist },
            cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(set, await browser.GetCardAsync(board, card.Id));
    }

    /// <summary>Saves the card dialog with what the Card given holds, and reads the Card back.</summary>
    private async Task<CardDto> SaveAsync(HttpClient browser, Guid boardId, CardDto card)
    {
        var response = await browser.SaveCardAsync(boardId, card.Id, SaveCardRequest.From(card));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return await browser.GetCardAsync(boardId, card.Id);
    }

    /// <summary>A new Card on a new Board, and the browser of its Owner.</summary>
    private async Task<(HttpClient Browser, Guid BoardId, CardDto Card)> NewCardAsync()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        var list = await browser.AddListAsync(board.Id, "To do");
        return (browser, board.Id, await browser.AddCardAsync(board.Id, list.Id));
    }
}
