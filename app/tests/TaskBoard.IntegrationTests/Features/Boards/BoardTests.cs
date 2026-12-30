using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.IntegrationTests.Infrastructure;
using TaskBoard.Rules.Boards;

namespace TaskBoard.IntegrationTests.Features.Boards;

public class BoardTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(TaskBoardApp.Alice, BoardRole.Owner)]
    [InlineData(TaskBoardApp.Bob, BoardRole.Member)]
    public async Task The_seeded_board_has_its_owner_and_member(string email, BoardRole role)
    {
        var client = await app.SignInAsync(email);

        var board = await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{await SeededBoardIdAsync(client)}", Cancel);

        Assert.Equal("Website relaunch", board!.Name);
        Assert.Equal(role, board.Role);
        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Bob Lind", BoardRole.Member)],
            board.Members.Select(member => (member.Name, member.Role)));
    }

    [Fact]
    public async Task A_new_board_is_owned_by_its_creator_and_listed_only_for_them()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var name = $"Autumn campaign {Guid.NewGuid():N}";

        var response = await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"  {name}  "), Cancel);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await alice.GetFromJsonAsync<BoardDetail>(response.Headers.Location, Cancel);
        Assert.Equal(name, created!.Name);
        Assert.Equal(BoardRole.Owner, created.Role);
        Assert.Equal("Alice Berg", Assert.Single(created.Members).Name);
        Assert.Contains(await ListAsync(alice), board => board.Id == created.Id && board.Name == name);
        Assert.DoesNotContain(await ListAsync(bob), board => board.Id == created.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_board_needs_a_name(string? name)
    {
        var client = await app.SignInAsync(TaskBoardApp.Alice);

        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name!), Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_non_member_gets_the_same_answer_as_for_a_board_that_does_not_exist()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var carol = await app.SignInAsync(TaskBoardApp.Carol);
        var boardId = await SeededBoardIdAsync(alice);

        var refused = await carol.GetAsync($"/api/boards/{boardId}", Cancel);
        var missing = await carol.GetAsync($"/api/boards/{Guid.NewGuid()}", Cancel);

        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(await missing.Content.ReadAsStringAsync(Cancel), await refused.Content.ReadAsStringAsync(Cancel));
        Assert.DoesNotContain(await ListAsync(carol), board => board.Id == boardId);
    }

    private static async Task<IReadOnlyList<BoardSummary>> ListAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Cancel))!;

    private static async Task<Guid> SeededBoardIdAsync(HttpClient client) =>
        (await ListAsync(client)).Single(board => board.Name == "Website relaunch").Id;
}
