using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using static TaskBoard.Api.Tests.TestCards;

namespace TaskBoard.Api.Tests;

public class AssigneeTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static Guid Member(BoardDetails board, string name) => board.Members.Single(m => m.Name == name).UserId;

    /// <summary>The names of a Card's Assignees as the Board has them.</summary>
    private static async Task<string[]> AssigneesOnBoard(HttpClient client, string title)
    {
        var board = await SeededBoard(client);
        var card = board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);
        return [.. card.AssigneeIds.Select(id => board.Members.Single(m => m.UserId == id).Name).Order()];
    }

    [Fact]
    public async Task Save_assigns_several_Members_and_unassigns_them()
    {
        var client = await app.SignInAsync();
        var board = await SeededBoard(client);
        Guid alice = Member(board, "Alice Berg"), bob = Member(board, "Bob Lind");
        var (url, opened) = await NewOpenedCard(client, "Teamwork");

        var assigned = await client.PutAsJsonAsync(url, opened with { AssigneeIds = [alice, bob, bob] });

        Assert.Equal(HttpStatusCode.NoContent, assigned.StatusCode);
        var both = await Open(client, url);
        Assert.Equivalent(new[] { alice, bob }, both.AssigneeIds, strict: true);
        Assert.Equal(["Alice Berg", "Bob Lind"], await AssigneesOnBoard(client, "Teamwork"));

        await client.PutAsJsonAsync(url, both with { AssigneeIds = [bob] });

        Assert.Equal([bob], (await Open(client, url)).AssigneeIds);
        Assert.Equal(["Bob Lind"], await AssigneesOnBoard(client, "Teamwork"));
    }

    [Fact]
    public async Task Only_Members_of_the_Board_can_be_assigned()
    {
        var client = await app.SignInAsync();
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var hers = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Carol's"));
        var carolId = (await carol.GetFromJsonAsync<BoardDetails>(hers.Headers.Location))!.Members.Single().UserId;
        var alice = Member(await SeededBoard(client), "Alice Berg");
        var (url, opened) = await NewOpenedCard(client, "Members only");

        foreach (var outsider in new[] { carolId, Guid.NewGuid() })
        {
            var response = await client.PutAsJsonAsync(url, opened with { Title = "Changed", AssigneeIds = [alice, outsider] });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var now = await Open(client, url);
        Assert.Equal("Members only", now.Title);
        Assert.Empty(now.AssigneeIds);
    }

    [Fact]
    public async Task A_change_of_Assignees_is_covered_by_the_conflict_check()
    {
        var alice = await app.SignInAsync();
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var board = await SeededBoard(alice);
        var (url, opened) = await NewOpenedCard(alice, "Contested");
        await bob.PutAsJsonAsync(url, opened with { AssigneeIds = [Member(board, "Bob Lind")] });

        var response = await alice.PutAsJsonAsync(url, opened with { AssigneeIds = [Member(board, "Alice Berg")] });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(["Bob Lind"], await AssigneesOnBoard(alice, "Contested"));
    }

    [Theory]
    [InlineData("Write the redirect map", "")]
    [InlineData("Choose an analytics tool", "Bob Lind")]
    [InlineData("Collect customer quotes", "")]
    [InlineData("Design the pricing page", "Alice Berg")]
    [InlineData("Move the blog to the new CMS", "Alice Berg,Bob Lind")]
    [InlineData("Accessibility audit", "Bob Lind")]
    [InlineData("Contact form with spam filter", "Alice Berg")]
    [InlineData("Set up the staging environment", "Bob Lind")]
    public async Task The_seed_has_the_assignments_of_the_task(string title, string names)
    {
        var client = await app.SignInAsync();

        Assert.Equal(names.Split(',', StringSplitOptions.RemoveEmptyEntries), await AssigneesOnBoard(client, title));
    }
}
