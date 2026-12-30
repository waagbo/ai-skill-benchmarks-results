using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class ArchiveTests(PostgresServer postgres)
{
    private const string Pricing = "Design the pricing page";
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<(BoardApp App, HttpClient Alice, BoardDetail Board)> StartAsync()
    {
        var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        return (app, alice, await alice.RelaunchAsync());
    }

    private static Task<HttpResponseMessage> ArchiveAsync(HttpClient client, Guid card, int version) =>
        client.PostAsJsonAsync($"/api/cards/{card}/archive", new CardVersionRequest(version), Ct);

    private static Task<HttpResponseMessage> RestoreAsync(HttpClient client, Guid card, int version) =>
        client.PostAsJsonAsync($"/api/cards/{card}/restore", new CardVersionRequest(version), Ct);

    private static async Task<ArchivedCard[]> ArchivedAsync(HttpClient client, Guid board) =>
        (await client.GetFromJsonAsync<ArchivedCard[]>($"/api/boards/{board}/archived-cards", Ct))!;

    private static async Task RemoveListAsync(HttpClient client, ListDto list)
    {
        foreach (var card in list.Cards)
        {
            (await ArchiveAsync(client, card.Id, card.Version)).EnsureSuccessStatusCode();
        }

        (await client.DeleteAsync($"/api/lists/{list.Id}", Ct)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Removing_a_card_archives_it_with_everything_it_had()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var card = board.Card(Pricing);

        (await ArchiveAsync(alice, card.Id, card.Version)).EnsureSuccessStatusCode();

        Assert.DoesNotContain((await alice.RelaunchAsync()).Lists.SelectMany(l => l.Cards), c => c.Id == card.Id);
        var entry = Assert.Single(await ArchivedAsync(alice, board.Id));
        Assert.Equal((Pricing, "In progress", 2), (entry.Title, entry.ListName, entry.Version));
        Assert.Equal(card.LabelIds, entry.LabelIds);
        Assert.True(DateTimeOffset.UtcNow - entry.ArchivedAt < TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.NotFound, (await alice.GetAsync($"/api/cards/{card.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Restoring_returns_the_card_to_the_bottom_of_its_list_with_its_content()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var before = await alice.CardAsync(board.Card(Pricing).Id);
        (await ArchiveAsync(alice, before.Id, before.Version)).EnsureSuccessStatusCode();

        (await RestoreAsync(alice, before.Id, 2)).EnsureSuccessStatusCode();

        Assert.Equal(["Move the blog to the new CMS", Pricing], (await alice.RelaunchAsync()).List("In progress").Cards.Select(c => c.Title));
        var after = await alice.CardAsync(before.Id);
        Assert.Equal((before.Title, before.Description, before.DueDate, 3), (after.Title, after.Description, after.DueDate, after.Version));
        Assert.Equal(before.Checklist, after.Checklist);
        Assert.Equal(before.LabelIds, after.LabelIds);
        Assert.Equal(before.AssigneeIds, after.AssigneeIds);
        Assert.Empty(await ArchivedAsync(alice, board.Id));
    }

    [Fact]
    public async Task If_the_list_is_gone_the_card_goes_to_the_first_list_and_with_none_it_waits()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        await RemoveListAsync(alice, board.List("Done"));
        var done = (await ArchivedAsync(alice, board.Id)).Single();
        Assert.Equal("Done", done.ListName);

        (await RestoreAsync(alice, done.Id, done.Version)).EnsureSuccessStatusCode();
        Assert.Equal(done.Title, (await alice.RelaunchAsync()).List("Backlog").Cards[^1].Title);

        foreach (var list in (await alice.RelaunchAsync()).Lists)
        {
            await RemoveListAsync(alice, list);
        }

        var waiting = (await ArchivedAsync(alice, board.Id))[0];
        var refused = await RestoreAsync(alice, waiting.Id, waiting.Version);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("Add a list first", await refused.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Outdated_requests_write_nothing()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var card = board.Card(Pricing);
        (await alice.SaveAsync(card.Id, (await alice.CardAsync(card.Id)).Unchanged())).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, (await ArchiveAsync(alice, card.Id, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await RestoreAsync(alice, card.Id, 2)).StatusCode); // not archived
        (await ArchiveAsync(alice, card.Id, 2)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await RestoreAsync(alice, card.Id, 2)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await ArchiveAsync(alice, card.Id, 3)).StatusCode); // already archived
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_sees_and_changes_nothing_archived()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var card = board.Card(Pricing);
        var carol = await app.SignedInAsync(Clients.Carol);
        Assert.Equal(HttpStatusCode.NotFound, (await ArchiveAsync(carol, card.Id, 1)).StatusCode);
        (await ArchiveAsync(alice, card.Id, 1)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/boards/{board.Id}/archived-cards", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RestoreAsync(carol, card.Id, 2)).StatusCode);
    }
}
