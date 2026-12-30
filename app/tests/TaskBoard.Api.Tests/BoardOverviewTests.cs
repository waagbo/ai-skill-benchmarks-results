using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Labels;

namespace TaskBoard.Api.Tests;

public class BoardOverviewTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static async Task<BoardSummary[]> BoardsOf(HttpClient client) =>
        (await client.GetFromJsonAsync<BoardSummary[]>("/api/boards"))!;

    [Theory]
    [InlineData(TaskBoardApp.Alice)]
    [InlineData(TaskBoardApp.Bob)]
    public async Task A_Member_sees_the_seeded_Board(string email)
    {
        var client = await app.SignInAsync(email);

        Assert.Contains(await BoardsOf(client), b => b.Name == "Website relaunch");
    }

    [Fact]
    public async Task A_new_Board_belongs_to_its_creator_alone_and_starts_with_the_default_Labels_and_no_Lists()
    {
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        Assert.Empty(await BoardsOf(carol));

        var response = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("  Summer fair "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = Assert.Single(await BoardsOf(carol));
        Assert.Equal("Summer fair", created.Name);
        var board = (await carol.GetFromJsonAsync<BoardDetails>(response.Headers.Location))!;
        Assert.Empty(board.Lists);
        var owner = Assert.Single(board.Members);
        Assert.Equal(("Carol Dahl", true), (owner.Name, owner.IsOwner));
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], board.Labels.Select(l => l.Name));
        Assert.DoesNotContain(await BoardsOf(await app.SignInAsync()), b => b.Id == created.Id);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("12345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901")]
    public async Task A_Board_needs_a_name_of_reasonable_length(string name)
    {
        var client = await app.SignInAsync(TaskBoardApp.Bob);
        var before = await BoardsOf(client);

        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(before, await BoardsOf(client));
    }
}
