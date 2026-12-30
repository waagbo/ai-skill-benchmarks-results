using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Infrastructure;

namespace TaskBoard.IntegrationTests.Features.Checklist;

public class ChecklistTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_seeded_cards_have_their_checklists()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var boards = await alice.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Cancel);
        var board = await alice.GetFromJsonAsync<BoardDetail>(
            $"/api/boards/{boards!.Single(board => board.Name == "Website relaunch").Id}", Cancel);

        var checklists = board!.Cards.Where(card => card.ChecklistTotal > 0)
            .Select(card => $"{card.Title}: {card.ChecklistDone} of {card.ChecklistTotal}")
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            [
                "Accessibility audit: 4 of 4", "Collect customer quotes: 0 of 4", "Design the pricing page: 3 of 5",
                "Move the blog to the new CMS: 6 of 9", "Set up the staging environment: 3 of 3",
            ],
            checklists);
    }

    [Fact]
    public async Task A_save_adds_ticks_renames_and_removes_items()
    {
        var card = await NewCardAsync();
        await card.SaveAsync(await card.OpenAsync(), items => items.AddRange([New("One"), New("  Two  "), New("Three"), New(" ")]));
        Assert.Equal(["[ ] One", "[ ] Two", "[ ] Three"], Describe(await card.OpenAsync()));

        var response = await card.SaveAsync(await card.OpenAsync(), items =>
        {
            items.RemoveAt(0);
            items[0].Done = true;
            items[1].Text = "Third";
            items.Add(New("Four"));
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["[x] Two", "[ ] Third", "[ ] Four"], Describe(await card.OpenAsync()));
        var summary = await card.SummaryAsync();
        Assert.Equal((1, 3), (summary.ChecklistDone, summary.ChecklistTotal));
    }

    [Fact]
    public async Task Ticking_an_item_makes_an_earlier_read_stale_and_saving_nothing_does_not()
    {
        var card = await NewCardAsync();
        await card.SaveAsync(await card.OpenAsync(), items => items.Add(New("One")));
        var opened = await card.OpenAsync();

        await card.SaveAsync(await card.OpenAsync(), _ => { });
        Assert.Equal(opened.Version, (await card.OpenAsync()).Version);
        await card.SaveAsync(await card.OpenAsync(), items => items[0].Done = true);
        var stale = await card.SaveAsync(opened, items => items[0].Text = "Overwrite");

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(["[x] One"], Describe(await card.OpenAsync()));
    }

    [Fact]
    public async Task A_save_with_an_emptied_or_foreign_item_is_refused_whole()
    {
        var card = await NewCardAsync();
        var other = await NewCardAsync();
        await card.SaveAsync(await card.OpenAsync(), items => items.Add(New("Kept")));
        await other.SaveAsync(await other.OpenAsync(), items => items.Add(New("Theirs")));
        var foreign = (await other.OpenAsync()).Fields.Checklist[0];

        var emptied = await card.SaveAsync(await card.OpenAsync(), items => items[0].Text = " ");
        var tooLong = await card.SaveAsync(await card.OpenAsync(), items => items.Add(New(new string('x', ChecklistItem.MaxTextLength + 1))));
        var taken = await card.SaveAsync(await card.OpenAsync(), items => items.Add(foreign));

        Assert.All([emptied, tooLong, taken], response => Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode));
        Assert.Equal(["[ ] Kept"], Describe(await card.OpenAsync()));
        Assert.Equal(["[ ] Theirs"], Describe(await other.OpenAsync()));
    }

    private static ChecklistItem New(string text) => new() { Text = text };

    private static IEnumerable<string> Describe(CardDetail card) =>
        card.Fields.Checklist.Select(item => $"[{(item.Done ? 'x' : ' ')}] {item.Text}");

    private async Task<TestCard> NewCardAsync()
    {
        var client = await app.SignInAsync(TaskBoardApp.Alice);
        var created = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Checklist {Guid.NewGuid():N}"), Cancel);
        var url = $"/api/boards/{(await created.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id}";
        var list = await client.PostAsJsonAsync($"{url}/lists", new CreateListRequest("First"), Cancel);
        var listId = (await list.Content.ReadFromJsonAsync<ListSummary>(Cancel))!.Id;
        var card = await client.PostAsJsonAsync($"{url}/cards", new CreateCardRequest(listId, "Card"), Cancel);
        return new TestCard(client, url, (await card.Content.ReadFromJsonAsync<CardSummary>(Cancel))!.Id);
    }

    private sealed record TestCard(HttpClient Client, string BoardUrl, Guid Id)
    {
        public async Task<CardDetail> OpenAsync() =>
            (await Client.GetFromJsonAsync<CardDetail>($"{BoardUrl}/cards/{Id}", Cancel))!;

        public async Task<CardSummary> SummaryAsync() =>
            (await Client.GetFromJsonAsync<BoardDetail>(BoardUrl, Cancel))!.Cards.Single(card => card.Id == Id);

        public Task<HttpResponseMessage> SaveAsync(CardDetail opened, Action<List<ChecklistItem>> edit)
        {
            var fields = opened.Fields with
            {
                Checklist = [.. opened.Fields.Checklist.Select(item => new ChecklistItem { Id = item.Id, Text = item.Text, Done = item.Done })],
            };
            edit(fields.Checklist);
            return Client.PutAsJsonAsync($"{BoardUrl}/cards/{Id}", new SaveCardRequest(opened.Version, fields), Cancel);
        }
    }
}
