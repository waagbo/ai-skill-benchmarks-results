using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Infrastructure;

namespace TaskBoard.IntegrationTests.Features.DueDates;

public class DueDateTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_due_date_is_set_changed_and_cleared_and_shows_on_the_board()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var created = await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Due {Guid.NewGuid():N}"), Cancel);
        var url = $"/api/boards/{(await created.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id}";
        var listResponse = await alice.PostAsJsonAsync($"{url}/lists", new CreateListRequest("List"), Cancel);
        var list = (await listResponse.Content.ReadFromJsonAsync<ListSummary>(Cancel))!.Id;
        var cardResponse = await alice.PostAsJsonAsync($"{url}/cards", new CreateCardRequest(list, "Card"), Cancel);
        var card = (await cardResponse.Content.ReadFromJsonAsync<CardSummary>(Cancel))!.Id;

        foreach (DateOnly? due in new DateOnly?[] { new DateOnly(2027, 1, 5), new DateOnly(2027, 2, 1), null })
        {
            var opened = (await alice.GetFromJsonAsync<CardDetail>($"{url}/cards/{card}", Cancel))!;
            var fields = opened.Fields with { DueDate = due };

            var saved = await alice.PutAsJsonAsync($"{url}/cards/{card}", new SaveCardRequest(opened.Version, fields), Cancel);

            Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
            var now = (await alice.GetFromJsonAsync<CardDetail>($"{url}/cards/{card}", Cancel))!;
            Assert.Equal(due, now.Fields.DueDate);
            Assert.Equal(opened.Version + 1, now.Version);
            var board = (await alice.GetFromJsonAsync<BoardDetail>(url, Cancel))!;
            Assert.Equal(due, Assert.Single(board.Cards).DueDate);
        }
    }

    [Fact]
    public async Task Seeded_due_dates_are_relative_to_the_day_of_seeding()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var boards = await alice.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Cancel);
        var id = boards!.Single(board => board.Name == "Website relaunch").Id;
        var board = (await alice.GetFromJsonAsync<BoardDetail>($"/api/boards/{id}", Cancel))!;
        var today = DateOnly.FromDateTime(DateTime.Today);

        var days = board.Cards.Where(card => card.DueDate is not null)
            .ToDictionary(card => card.Title, card => card.DueDate!.Value.DayNumber - today.DayNumber);

        Assert.Equal(
            new Dictionary<string, int>
            {
                ["Choose an analytics tool"] = 14,
                ["Design the pricing page"] = 2,
                ["Move the blog to the new CMS"] = -1,
                ["Accessibility audit"] = 1,
            },
            days);
    }
}
