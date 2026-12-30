using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Lists;

namespace TaskBoard.Api.Tests;

public class ListTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static async Task<Guid> NewBoard(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Lists"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardSummary>())!.Id;
    }

    private static Task<HttpResponseMessage> Add(HttpClient client, Guid boardId, string name) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/lists", new ListNameRequest(name));

    private static async Task<IReadOnlyList<ListInfo>> Lists(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDetails>($"/api/boards/{boardId}"))!.Lists;

    private static async Task<IEnumerable<string>> Names(HttpClient client, Guid boardId) =>
        (await Lists(client, boardId)).Select(l => l.Name);

    [Fact]
    public async Task A_Member_adds_Lists_at_the_end()
    {
        var client = await app.SignInAsync();
        var boardId = await NewBoard(client);

        var response = await Add(client, boardId, "  Ideas ");
        await Add(client, boardId, "Doing");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(["Ideas", "Doing"], await Names(client, boardId));
    }

    private static Task<HttpResponseMessage> Rename(HttpClient client, Guid boardId, Guid listId, string name) =>
        client.PutAsJsonAsync($"/api/boards/{boardId}/lists/{listId}/name", new ListNameRequest(name));

    private static Task<HttpResponseMessage> Move(HttpClient client, Guid boardId, Guid listId, ListDirection direction) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/lists/{listId}/move", new MoveListRequest(direction));

    private static async Task<Guid> IdOf(HttpClient client, Guid boardId, string name) =>
        (await Lists(client, boardId)).Single(l => l.Name == name).Id;

    private async Task<(HttpClient Client, Guid BoardId)> BoardWith(params string[] names)
    {
        var client = await app.SignInAsync();
        var boardId = await NewBoard(client);
        foreach (var name in names)
            (await Add(client, boardId, name)).EnsureSuccessStatusCode();
        return (client, boardId);
    }

    [Fact]
    public async Task A_Member_renames_a_List()
    {
        var (client, boardId) = await BoardWith("Ideas", "Doing");

        var response = await Rename(client, boardId, await IdOf(client, boardId, "Ideas"), " Someday ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Someday", "Doing"], await Names(client, boardId));
    }

    [Fact]
    public async Task A_Member_moves_a_List_left_and_right_and_the_order_is_kept()
    {
        var (client, boardId) = await BoardWith("A", "B", "C");
        var c = await IdOf(client, boardId, "C");

        var response = await Move(client, boardId, c, ListDirection.Left);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["A", "C", "B"], await Names(client, boardId));

        await Move(client, boardId, c, ListDirection.Left);
        Assert.Equal(["C", "A", "B"], await Names(client, boardId));

        await Move(client, boardId, c, ListDirection.Right);
        Assert.Equal(["A", "C", "B"], await Names(client, boardId));
    }

    [Fact]
    public async Task Moving_past_an_end_changes_nothing()
    {
        var (client, boardId) = await BoardWith("A", "B");

        var left = await Move(client, boardId, await IdOf(client, boardId, "A"), ListDirection.Left);
        var right = await Move(client, boardId, await IdOf(client, boardId, "B"), ListDirection.Right);

        Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);
        Assert.Equal(["A", "B"], await Names(client, boardId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_name_is_refused(string name)
    {
        var (client, boardId) = await BoardWith("Ideas");

        var added = await Add(client, boardId, name);
        var renamed = await Rename(client, boardId, await IdOf(client, boardId, "Ideas"), name);

        Assert.Equal(HttpStatusCode.BadRequest, added.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, renamed.StatusCode);
        Assert.Equal(["Ideas"], await Names(client, boardId));
    }

    [Fact]
    public async Task A_non_Member_cannot_change_Lists()
    {
        var (client, boardId) = await BoardWith("A", "B");
        var a = await IdOf(client, boardId, "A");
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var carolsBoard = await NewBoard(carol);

        HttpResponseMessage[] responses =
        [
            await Add(carol, boardId, "Mine"),
            await Rename(carol, boardId, a, "Mine"),
            await Move(carol, boardId, a, ListDirection.Right),
            // Through a Board that Carol is a Member of.
            await Rename(carol, carolsBoard, a, "Mine"),
            await Move(carol, carolsBoard, a, ListDirection.Right),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(["A", "B"], await Names(client, boardId));
    }

    [Fact]
    public async Task Lists_added_at_the_same_moment_can_still_be_put_in_any_order()
    {
        var (client, boardId) = await BoardWith();

        await Task.WhenAll(Enumerable.Range(1, 8).Select(i => Add(client, boardId, $"L{i}")));

        var before = await Lists(client, boardId);
        Assert.Equal(8, before.Count);
        for (var i = 1; i < before.Count; i++)
        {
            var response = await Move(client, boardId, before[i].Id, ListDirection.Left);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
    }
}
