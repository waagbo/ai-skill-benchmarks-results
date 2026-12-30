using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using TaskBoard.Shared.Lists;

namespace TaskBoard.Api.Tests;

public class ListRemovalTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private async Task<(HttpClient Client, string Board)> BoardWith(params string[] lists)
    {
        var client = await app.SignInAsync();
        var created = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Removal"));
        var board = created.Headers.Location!.ToString();
        foreach (var name in lists)
            (await client.PostAsJsonAsync($"{board}/lists", new ListNameRequest(name))).EnsureSuccessStatusCode();
        return (client, board);
    }

    private static async Task<IReadOnlyList<ListInfo>> Lists(HttpClient client, string board) =>
        (await client.GetFromJsonAsync<BoardDetails>(board))!.Lists;

    private static async Task<ListInfo> List(HttpClient client, string board, string name) =>
        (await Lists(client, board)).Single(l => l.Name == name);

    private static async Task<string[]> Names(HttpClient client, string board) =>
        [.. (await Lists(client, board)).Select(l => l.Name)];

    private static Task<HttpResponseMessage> AddCard(HttpClient client, string board, Guid listId, string title) =>
        client.PostAsJsonAsync($"{board}/lists/{listId}/cards", new AddCardRequest(title));

    private static async Task<string> NewCard(HttpClient client, string board, string list, string title) =>
        (await AddCard(client, board, (await List(client, board, list)).Id, title)).Headers.Location!.ToString();

    private static Task<HttpResponseMessage> Remove(HttpClient client, string board, Guid listId) =>
        client.DeleteAsync($"{board}/lists/{listId}");

    private static async Task<Guid> Removed(HttpClient client, string board, string name)
    {
        var id = (await List(client, board, name)).Id;
        (await Remove(client, board, id)).EnsureSuccessStatusCode();
        return id;
    }

    private static async Task<ArchivedCard[]> Archived(HttpClient client, string board) =>
        (await client.GetFromJsonAsync<ArchivedCard[]>($"{board}/cards/archived"))!;

    private static Task<HttpResponseMessage> Restore(HttpClient client, string card, Guid? listId = null) =>
        listId is null
            ? client.PostAsync($"{card}/restore", null)
            : client.PostAsJsonAsync($"{card}/restore", new RestoreCardRequest(listId));

    private static async Task<string?> Reason(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Title;

    /// <summary>A Board with the Lists "Old" (removed, with one Archived Card) and "Next".</summary>
    private async Task<(HttpClient Client, string Board, string Card, Guid Old)> CardOfRemovedList()
    {
        var (client, board) = await BoardWith("Old", "Next");
        var card = await NewCard(client, board, "Old", "Kept");
        await client.PostAsync($"{card}/archive", null);
        return (client, board, card, await Removed(client, board, "Old"));
    }

    [Fact]
    public async Task A_Member_removes_a_List_without_Cards()
    {
        var (client, board) = await BoardWith("A", "B", "C");

        var response = await Remove(client, board, (await List(client, board, "B")).Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["A", "C"], await Names(client, board));
    }

    [Fact]
    public async Task A_List_whose_Cards_are_all_archived_is_removed_and_its_Cards_are_kept()
    {
        var (client, board, _, _) = await CardOfRemovedList();

        Assert.Equal(["Next"], await Names(client, board));
        var archived = Assert.Single(await Archived(client, board));
        Assert.Equal(("Kept", "Old", true), (archived.Title, archived.ListName, archived.ListRemoved));
    }

    [Fact]
    public async Task Removing_a_List_with_Cards_is_refused_with_a_reason()
    {
        var (client, board) = await BoardWith("Busy");
        await NewCard(client, board, "Busy", "Work");

        var response = await Remove(client, board, (await List(client, board, "Busy")).Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Move or archive the cards in this list before removing it.", await Reason(response));
        Assert.Equal("Work", Assert.Single((await List(client, board, "Busy")).Cards).Title);
    }

    [Fact]
    public async Task A_removed_List_takes_no_Cards_and_no_changes()
    {
        var (client, board) = await BoardWith("A", "Gone", "B");
        var card = await NewCard(client, board, "A", "Stays");
        var opened = (await client.GetFromJsonAsync<CardFields>(card))!;
        var summary = Assert.Single((await List(client, board, "A")).Cards);
        var gone = await Removed(client, board, "Gone");

        var added = await AddCard(client, board, gone, "New");
        var saved = await client.PutAsJsonAsync(card, opened with { ListId = gone });
        var dragged = await client.PostAsJsonAsync($"{card}/move", new MoveCardRequest(gone, null, opened.ListId, summary.Rank));
        var renamed = await client.PutAsJsonAsync($"{board}/lists/{gone}/name", new ListNameRequest("Back"));
        var reordered = await client.PostAsJsonAsync($"{board}/lists/{gone}/move", new MoveListRequest(ListDirection.Left));
        var removedAgain = await Remove(client, board, gone);

        Assert.Equal(HttpStatusCode.NotFound, added.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, saved.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, dragged.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, renamed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, reordered.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, removedAgain.StatusCode);
        Assert.Equal("Stays", Assert.Single((await List(client, board, "A")).Cards).Title);
    }

    [Fact]
    public async Task Reordering_passes_over_a_removed_List()
    {
        var (client, board) = await BoardWith("A", "Gone", "B");
        await Removed(client, board, "Gone");

        await client.PostAsJsonAsync($"{board}/lists/{(await List(client, board, "B")).Id}/move", new MoveListRequest(ListDirection.Left));

        Assert.Equal(["B", "A"], await Names(client, board));
    }

    [Fact]
    public async Task Restoring_a_Card_of_a_removed_List_needs_another_List()
    {
        var (client, board, card, old) = await CardOfRemovedList();

        var without = await Restore(client, card);
        var withRemoved = await Restore(client, card, old);

        Assert.Equal(HttpStatusCode.Conflict, without.StatusCode);
        Assert.Equal("The list this card was in has been removed. Choose another list.", await Reason(without));
        Assert.Equal(HttpStatusCode.Conflict, withRemoved.StatusCode);
        Assert.Single(await Archived(client, board));
    }

    [Fact]
    public async Task A_Card_of_a_removed_List_is_restored_to_the_bottom_of_the_chosen_List()
    {
        var (client, board, card, _) = await CardOfRemovedList();
        await NewCard(client, board, "Next", "Already there");

        var response = await Restore(client, card, (await List(client, board, "Next")).Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Already there", "Kept"], (await List(client, board, "Next")).Cards.Select(c => c.Title));
        Assert.Empty(await Archived(client, board));
    }

    [Fact]
    public async Task A_Card_cannot_be_restored_to_a_List_of_another_Board()
    {
        var (client, board, card, _) = await CardOfRemovedList();
        var (_, other) = await BoardWith("Elsewhere");

        var response = await Restore(client, card, (await List(client, other, "Elsewhere")).Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Single(await Archived(client, board));
    }

    [Fact]
    public async Task A_non_Member_cannot_remove_a_List()
    {
        var (client, board) = await BoardWith("A");
        var a = (await List(client, board, "A")).Id;
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var hers = (await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Carol's"))).Headers.Location!.ToString();

        var direct = await Remove(carol, board, a);
        var viaHers = await Remove(carol, hers, a);

        Assert.Equal(HttpStatusCode.NotFound, direct.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, viaHers.StatusCode);
        Assert.Equal(["A"], await Names(client, board));
    }

    [Fact]
    public async Task A_Card_added_while_its_List_is_removed_is_never_hidden_with_it()
    {
        var (client, board) = await BoardWith();
        for (var i = 0; i < 20; i++)
        {
            (await client.PostAsJsonAsync($"{board}/lists", new ListNameRequest($"R{i}"))).EnsureSuccessStatusCode();
            var id = (await List(client, board, $"R{i}")).Id;

            var add = AddCard(client, board, id, "Racing");
            var remove = Remove(client, board, id);
            await Task.WhenAll(add, remove);

            // Exactly one of the two wins.
            Assert.NotEqual((await add).IsSuccessStatusCode, (await remove).IsSuccessStatusCode);
        }
    }
}
