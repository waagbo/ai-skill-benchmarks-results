using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class BoardTests(PostgresServer postgres)
{
    [Fact]
    public async Task A_signed_in_user_creates_a_board_and_owns_it()
    {
        await using var app = new TestApp(postgres);
        await app.CreateUserAsync("carol@example.test", "Carol Dahl");
        var carol = await app.SignedInAsync("carol@example.test");
        Assert.Empty((await carol.OverviewAsync()).Boards);

        var id = await carol.CreateBoardAsync("  Garden  ");

        Assert.Equal(new BoardSummary(id, "Garden"), Assert.Single((await carol.OverviewAsync()).Boards));
        var board = await carol.BoardAsync(id);
        Assert.True(board.IsOwner);
        Assert.Equal("Carol Dahl", Assert.Single(board.Members).Name);
    }

    [Fact]
    public async Task Sending_the_same_new_board_twice_creates_one()
    {
        await using var team = await Team.CreateAsync(postgres);
        var request = new CreateBoardRequest(Guid.NewGuid(), "Garden");

        await (await team.Carol.PostAsync("/api/boards", request)).AssertDoneAsync();
        await (await team.Carol.PostAsync("/api/boards", request)).AssertDoneAsync();

        Assert.Single((await team.Carol.OverviewAsync()).Boards);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("x", 101)]
    [InlineData("a\0b")]
    public async Task A_board_name_has_1_to_100_characters(string name, int repeat = 1)
    {
        await using var app = new TestApp(postgres);
        await app.CreateUserAsync("carol@example.test", "Carol Dahl");
        var carol = await app.SignedInAsync("carol@example.test");

        var response = await carol.PostAsync("/api/boards", new CreateBoardRequest(Guid.NewGuid(), string.Concat(Enumerable.Repeat(name, repeat))));

        await response.AssertRefusedAsync(HttpStatusCode.BadRequest, "invalid");
    }

    [Fact]
    public async Task A_request_with_missing_fields_is_refused()
    {
        await using var team = await Team.CreateAsync(postgres);

        var response = await team.Alice.PostAsync("/api/boards", new { id = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Only_members_see_a_board_and_for_others_it_does_not_exist()
    {
        await using var team = await Team.CreateAsync(postgres);

        Assert.Equal("Website relaunch", (await team.Bob.BoardAsync(team.Board)).Name);
        Assert.Empty((await team.Carol.OverviewAsync()).Boards);
        await (await team.Carol.GetAsync(team.Url, TestContext.Current.CancellationToken)).AssertRefusedAsync(HttpStatusCode.NotFound, "board_not_found");
        await (await team.Carol.GetAsync($"/api/boards/{Guid.NewGuid()}", TestContext.Current.CancellationToken)).AssertRefusedAsync(HttpStatusCode.NotFound, "board_not_found");
    }

    [Fact]
    public async Task The_owner_adds_an_existing_user_by_email_address_and_every_member_sees_the_members()
    {
        await using var team = await Team.CreateAsync(postgres);

        await (await team.Alice.AddMemberAsync(team.Board, "  CAROL@example.test ")).AssertDoneAsync();
        await (await team.Alice.AddMemberAsync(team.Board, "carol@example.test")).AssertDoneAsync();

        var members = (await team.Bob.BoardAsync(team.Board)).Members;
        Assert.Equal(["Alice Berg", "Bob Lind", "Carol Dahl"], members.Select(m => m.Name));
        Assert.Equal(["Alice Berg"], members.Where(m => m.IsOwner).Select(m => m.Name));
        Assert.False((await team.Carol.BoardAsync(team.Board)).IsOwner);
    }

    [Fact]
    public async Task An_unknown_email_address_is_named_as_such()
    {
        await using var team = await Team.CreateAsync(postgres);

        var response = await team.Alice.AddMemberAsync(team.Board, "dave@example.test");

        var error = await response.Content.ReadFromJsonAsync<ErrorDto>(TestContext.Current.CancellationToken);
        Assert.Equal(new ErrorDto("unknown_email", "No user has the email address dave@example.test."), error);
    }

    [Fact]
    public async Task Only_the_owner_adds_and_removes_members_and_deletes_and_restores_the_board()
    {
        await using var team = await Team.CreateAsync(postgres);

        await (await team.Bob.AddMemberAsync(team.Board, "carol@example.test")).AssertRefusedAsync(HttpStatusCode.Forbidden, "not_owner");
        await (await team.Bob.RemoveAsync($"{team.Url}/members/{team.AliceId}")).AssertRefusedAsync(HttpStatusCode.Forbidden, "not_owner");
        await (await team.Bob.RemoveAsync(team.Url)).AssertRefusedAsync(HttpStatusCode.Forbidden, "not_owner");
        await (await team.Bob.PostAsync($"{team.Url}/restore")).AssertRefusedAsync(HttpStatusCode.Forbidden, "not_owner");
        Assert.Equal(2, (await team.Alice.BoardAsync(team.Board)).Members.Count);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        await using var team = await Team.CreateAsync(postgres);

        var response = await team.Alice.RemoveAsync($"{team.Url}/members/{team.AliceId}");

        await response.AssertRefusedAsync(HttpStatusCode.Conflict, "owner_stays");
    }

    [Fact]
    public async Task A_removed_member_no_longer_finds_the_board()
    {
        await using var team = await Team.CreateAsync(postgres);

        await (await team.Alice.RemoveAsync($"{team.Url}/members/{team.BobId}")).AssertDoneAsync();
        await (await team.Alice.RemoveAsync($"{team.Url}/members/{team.BobId}")).AssertDoneAsync();

        await (await team.Bob.GetAsync(team.Url, TestContext.Current.CancellationToken)).AssertRefusedAsync(HttpStatusCode.NotFound, "board_not_found");
        Assert.Empty((await team.Bob.OverviewAsync()).Boards);
    }

    [Fact]
    public async Task A_deleted_board_disappears_for_members_and_the_owner_can_restore_it()
    {
        await using var team = await Team.CreateAsync(postgres);

        await (await team.Alice.RemoveAsync(team.Url)).AssertDoneAsync();
        await (await team.Alice.RemoveAsync(team.Url)).AssertDoneAsync();

        await (await team.Alice.GetAsync(team.Url, TestContext.Current.CancellationToken)).AssertRefusedAsync(HttpStatusCode.NotFound, "board_not_found");
        await (await team.Bob.GetAsync(team.Url, TestContext.Current.CancellationToken)).AssertRefusedAsync(HttpStatusCode.NotFound, "board_not_found");
        await (await team.Bob.PostAsync($"{team.Url}/restore")).AssertRefusedAsync(HttpStatusCode.NotFound, "board_not_found");
        var deleted = await team.Alice.OverviewAsync();
        Assert.Empty(deleted.Boards);
        Assert.Equal("Website relaunch", Assert.Single(deleted.DeletedBoards).Name);
        Assert.Empty((await team.Bob.OverviewAsync()).DeletedBoards);

        await (await team.Alice.PostAsync($"{team.Url}/restore")).AssertDoneAsync();
        await (await team.Alice.PostAsync($"{team.Url}/restore")).AssertDoneAsync();

        Assert.Equal(2, (await team.Bob.BoardAsync(team.Board)).Members.Count);
        Assert.Empty((await team.Alice.OverviewAsync()).DeletedBoards);
    }
}
