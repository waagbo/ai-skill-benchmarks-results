using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using static TaskBoard.Api.Tests.TestCards;

namespace TaskBoard.Api.Tests;

public class ArchiveTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static string[] Titles(BoardDetails board, string list) =>
        [.. board.Lists.Single(l => l.Name == list).Cards.Select(c => c.Title)];

    private static Task<HttpResponseMessage> Archive(HttpClient client, string card) =>
        client.PostAsync($"{card}/archive", null);

    [Fact]
    public async Task An_archived_Card_is_gone_from_the_Board()
    {
        var client = await app.SignInAsync(TaskBoardApp.Bob);
        var card = await NewCard(client, "Obsolete");

        var response = await Archive(client, card);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain("Obsolete", Titles(await SeededBoard(client), "Backlog"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(card)).StatusCode);
    }

    [Fact]
    public async Task A_Save_of_a_Card_archived_meanwhile_is_refused()
    {
        var alice = await app.SignInAsync();
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var card = await NewCard(alice, "Going away");
        var opened = await Open(alice, card);
        await Archive(bob, card);

        var response = await alice.PutAsJsonAsync(card, opened with { Title = "Too late" });
        // Not even with the version the Card has now.
        var guessed = await alice.PutAsJsonAsync(card, opened with { Version = opened.Version + 1, Title = "Too late" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, guessed.StatusCode);
    }

    private static async Task<ArchivedCard[]> Archived(HttpClient client) =>
        (await client.GetFromJsonAsync<ArchivedCard[]>($"/api/boards/{(await SeededBoard(client)).Id}/cards/archived"))!;

    private static Task<HttpResponseMessage> Restore(HttpClient client, string card) =>
        client.PostAsync($"{card}/restore", null);

    [Fact]
    public async Task The_Board_lists_its_Archived_Cards_with_the_List_they_were_in()
    {
        var client = await app.SignInAsync();
        var card = await NewCard(client, "Listed");
        await NewCard(client, "Still active");

        await Archive(client, card);

        var archived = await Archived(client);
        Assert.Equal("Backlog", Assert.Single(archived, c => c.Title == "Listed").ListName);
        Assert.DoesNotContain(archived, c => c.Title == "Still active");
    }

    [Fact]
    public async Task Restore_puts_the_Card_at_the_bottom_of_its_old_List_with_its_fields()
    {
        var client = await app.SignInAsync();
        var card = await NewCard(client, "Comes back");
        await client.PutAsJsonAsync(card, (await Open(client, card)) with { Description = "Kept" });
        var before = await Open(client, card);
        await NewCard(client, "Added later");
        await Archive(client, card);
        var others = Titles(await SeededBoard(client), "Backlog");

        var response = await Restore(client, card);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        string[] expected = [.. others, "Comes back"];
        Assert.Equal(expected, Titles(await SeededBoard(client), "Backlog"));
        var after = await Open(client, card);
        // Archiving and restoring are changes, so a dialog opened before them is out of date.
        Assert.True(after.Version > before.Version);
        Assert.Equivalent(before with { Version = after.Version }, after, strict: true);
        Assert.DoesNotContain(await Archived(client), c => c.Title == "Comes back");
    }

    [Fact]
    public async Task Restoring_a_Card_that_is_on_the_Board_does_not_move_it()
    {
        var client = await app.SignInAsync();
        var card = await NewCard(client, "Never left");
        await NewCard(client, "Below it");
        var order = Titles(await SeededBoard(client), "Backlog");

        var response = await Restore(client, card);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(order, Titles(await SeededBoard(client), "Backlog"));
    }

    [Fact]
    public async Task Archived_Cards_are_only_reachable_through_their_own_Board_and_by_Members()
    {
        var alice = await app.SignInAsync();
        var active = await NewCard(alice, "Not yours to remove");
        var archived = await NewCard(alice, "Not yours to restore");
        await Archive(alice, archived);
        var boardId = (await SeededBoard(alice)).Id;
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var hers = (await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Carol's"))).Headers.Location;
        string ViaHers(string card) => $"{hers}/cards/{card.Split('/')[^1]}";

        HttpResponseMessage[] responses =
        [
            await carol.GetAsync($"/api/boards/{boardId}/cards/archived"),
            await Archive(carol, active),
            await Archive(carol, ViaHers(active)),
            await Restore(carol, archived),
            await Restore(carol, ViaHers(archived)),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Empty((await carol.GetFromJsonAsync<ArchivedCard[]>($"{hers}/cards/archived"))!);
        Assert.Contains("Not yours to remove", Titles(await SeededBoard(alice), "Backlog"));
        Assert.DoesNotContain("Not yours to restore", Titles(await SeededBoard(alice), "Backlog"));
    }
}
