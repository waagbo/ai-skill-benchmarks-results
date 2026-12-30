using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;
using TaskBoard.Contracts.Members;
using TaskBoard.IntegrationTests.Infrastructure;

namespace TaskBoard.IntegrationTests.Features.Assignees;

public class AssigneeTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_seeded_cards_have_their_assignees()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var boards = await alice.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Cancel);
        var board = await BoardAsync(alice, boards!.Single(board => board.Name == "Website relaunch").Id);
        var names = board.Members.ToDictionary(member => member.UserId, member => member.Name.Split(' ')[0]);

        var assigned = board.Cards.ToDictionary(
            card => card.Title, card => string.Join(", ", card.AssigneeIds.Select(id => names[id]).Order()));

        Assert.Equal("", assigned["Write the redirect map"]);
        Assert.Equal("Bob", assigned["Choose an analytics tool"]);
        Assert.Equal("", assigned["Collect customer quotes"]);
        Assert.Equal("Alice", assigned["Design the pricing page"]);
        Assert.Equal("Alice, Bob", assigned["Move the blog to the new CMS"]);
        Assert.Equal("Bob", assigned["Accessibility audit"]);
        Assert.Equal("Alice", assigned["Contact form with spam filter"]);
        Assert.Equal("Bob", assigned["Set up the staging environment"]);
    }

    [Fact]
    public async Task A_save_assigns_and_unassigns_members_and_makes_older_versions_stale()
    {
        var test = await NewAsync();
        var opened = await test.OpenAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await test.AssignAsync(opened, test.Alice, test.Bob)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await test.AssignAsync(opened)).StatusCode);

        var both = await test.OpenAsync();
        Assert.Equal(new[] { test.Alice, test.Bob }.Order(), both.Fields.AssigneeIds.Order());
        Assert.Equal(HttpStatusCode.NoContent, (await test.AssignAsync(both, test.Bob)).StatusCode);
        Assert.Equal([test.Bob], (await test.OpenAsync()).Fields.AssigneeIds);
        Assert.Equal([test.Bob], Assert.Single((await BoardAsync(test.Client, test.Id)).Cards).AssigneeIds);
    }

    [Fact]
    public async Task A_save_that_keeps_the_assignees_leaves_others_able_to_save()
    {
        var test = await NewAsync();
        await test.AssignAsync(await test.OpenAsync(), test.Alice, test.Bob);
        var opened = await test.OpenAsync();

        await test.AssignAsync(opened, test.Bob, test.Alice, test.Bob);

        Assert.Equal(HttpStatusCode.NoContent, (await test.AssignAsync(opened, test.Alice)).StatusCode);
    }

    [Fact]
    public async Task Only_members_of_the_board_can_be_assigned()
    {
        var test = await NewAsync();
        var carols = await NewAsync(TaskBoardApp.Carol);

        var response = await test.AssignAsync(await test.OpenAsync(), test.Alice, carols.Alice);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await test.OpenAsync()).Fields.AssigneeIds);
    }

    [Fact]
    public async Task Removing_a_member_unassigns_them_and_makes_open_cards_stale()
    {
        var test = await NewAsync();
        await test.AssignAsync(await test.OpenAsync(), test.Alice, test.Bob);
        var opened = await test.OpenAsync();

        var removed = await test.Client.DeleteAsync($"/api/boards/{test.Id}/members/{test.Bob}", Cancel);

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal([test.Alice], (await test.OpenAsync()).Fields.AssigneeIds);
        Assert.Equal(HttpStatusCode.Conflict, (await test.AssignAsync(opened, test.Alice, test.Bob)).StatusCode);
    }

    private static async Task<BoardDetail> BoardAsync(HttpClient client, Guid board) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{board}", Cancel))!;

    /// <summary>A new Board with one Card; its Owner is <c>Alice</c> here, and Bob is a Member too.</summary>
    private async Task<TestBoard> NewAsync(string owner = TaskBoardApp.Alice)
    {
        var client = await app.SignInAsync(owner);
        var created = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Assignees {Guid.NewGuid():N}"), Cancel);
        var board = (await created.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id;
        await client.PostAsJsonAsync($"/api/boards/{board}/members", new AddMemberRequest(TaskBoardApp.Bob), Cancel);
        var added = await client.PostAsJsonAsync($"/api/boards/{board}/lists", new CreateListRequest("List"), Cancel);
        var list = (await added.Content.ReadFromJsonAsync<ListSummary>(Cancel))!.Id;
        var card = await client.PostAsJsonAsync($"/api/boards/{board}/cards", new CreateCardRequest(list, "Card"), Cancel);
        var members = (await BoardAsync(client, board)).Members;

        return new TestBoard(
            client, board, (await card.Content.ReadFromJsonAsync<CardSummary>(Cancel))!.Id,
            members[0].UserId, members.Single(member => member.Email == TaskBoardApp.Bob).UserId);
    }

    private sealed record TestBoard(HttpClient Client, Guid Id, Guid Card, Guid Alice, Guid Bob)
    {
        public async Task<CardDetail> OpenAsync() =>
            (await Client.GetFromJsonAsync<CardDetail>($"/api/boards/{Id}/cards/{Card}", Cancel))!;

        public Task<HttpResponseMessage> AssignAsync(CardDetail opened, params Guid[] assignees) =>
            Client.PutAsJsonAsync(
                $"/api/boards/{Id}/cards/{Card}",
                new SaveCardRequest(opened.Version, opened.Fields with { AssigneeIds = assignees }), Cancel);
    }
}
