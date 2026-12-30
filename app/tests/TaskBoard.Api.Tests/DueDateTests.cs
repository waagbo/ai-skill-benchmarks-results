using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class DueDateTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Due_date_is_set_changed_and_cleared_by_saving_the_Card()
    {
        var (client, board, card) = await NewCardAsync();
        Assert.Null(card.DueDate);

        foreach (var dueDate in new DateOnly?[] { new(2026, 12, 30), new(2027, 1, 11), null })
        {
            var current = await client.GetCardAsync(board, card.Id);
            var response = await client.PutCardAsync(board, current with { DueDate = dueDate });

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(dueDate, (await client.GetCardAsync(board, card.Id)).DueDate);
            Assert.Equal(dueDate, Assert.Single((await client.GetBoardAsync(board)).Cards).DueDate);
        }
    }

    [Fact]
    public async Task A_Due_date_is_a_day_without_a_time_both_ways()
    {
        var (client, board, card) = await NewCardAsync();
        var withTime = JsonSerializer.SerializeToNode(card, JsonSerializerOptions.Web)!;
        withTime["dueDate"] = "2026-12-30T12:00:00";

        var refused = await client.PutAsJsonAsync($"/api/boards/{board}/cards/{card.Id}", withTime, Ct);
        await client.PutCardAsync(board, card with { DueDate = new(2026, 12, 30) });
        var sent = await client.GetFromJsonAsync<JsonElement>($"/api/boards/{board}/cards/{card.Id}", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("2026-12-30", sent.GetProperty("dueDate").GetString());
    }

    [Fact]
    public async Task Website_relaunch_is_seeded_with_Due_dates_counted_from_today()
    {
        var client = await app.SignedInClientAsync("bob@example.test");
        var seeded = Assert.Single(await client.ListBoardsAsync(), board => board.Name == "Website relaunch");
        var today = DateOnly.FromDateTime(DateTime.Now);

        var view = await client.GetBoardAsync(seeded.Id);

        var dueDates = view.Cards.Where(card => card.DueDate is not null)
            .ToDictionary(card => card.Title, card => card.DueDate!.Value.DayNumber - today.DayNumber);
        Assert.Equal(
            new Dictionary<string, int>
            {
                ["Choose an analytics tool"] = 14,
                ["Design the pricing page"] = 2,
                ["Move the blog to the new CMS"] = -1,
                ["Accessibility audit"] = 1,
            },
            dueDates);
    }

    private async Task<(HttpClient Client, Guid Board, CardData Card)> NewCardAsync()
    {
        var client = await app.SignedInClientAsync(await app.CreateUserAsync());
        var (board, lists) = await client.CreateBoardWithListsAsync("Backlog");
        return (client, board, await client.AddCardAsync(board, lists[0].Id, "Card"));
    }
}
