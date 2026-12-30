using System.Net;
using TaskBoard.Rules;

namespace TaskBoard.Api.Tests;

public sealed class BoardTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("alice@example.test", BoardRole.Owner)]
    [InlineData("bob@example.test", BoardRole.Member)]
    public async Task Website_relaunch_is_seeded_with_Alice_as_Owner_and_Bob_as_Member(string email, BoardRole role)
    {
        var client = await app.SignedInClientAsync(email);

        // Other tests may give these Users more Boards, so look for this one.
        var seeded = Assert.Single(await client.ListBoardsAsync(), board => board.Name == "Website relaunch");
        var board = await client.GetBoardAsync(seeded.Id);

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Bob Lind", BoardRole.Member)],
            board.Members.Select(member => (member.Name, member.Role)));
        Assert.Contains(board.Members, member => member.Role == role);
    }

    [Fact]
    public async Task Carol_has_no_Boards()
    {
        var client = await app.SignedInClientAsync("carol@example.test");

        Assert.Empty(await client.ListBoardsAsync());
    }

    [Fact]
    public async Task A_new_User_has_no_Boards_and_becomes_the_Owner_of_the_one_they_create()
    {
        var client = await app.SignedInClientAsync(await app.CreateUserAsync("Dora Ek"));
        Assert.Empty(await client.ListBoardsAsync());

        var created = await client.CreateBoardAsync("  Spring campaign  ");

        Assert.Equal("Spring campaign", created.Name);
        Assert.Equal([created], await client.ListBoardsAsync());
        var board = await client.GetBoardAsync(created.Id);
        Assert.Equal("Spring campaign", board.Name);
        var member = Assert.Single(board.Members);
        Assert.Equal(("Dora Ek", BoardRole.Owner), (member.Name, member.Role));
    }

    [Fact]
    public async Task Each_User_sees_only_their_own_Boards()
    {
        var first = await app.SignedInClientAsync(await app.CreateUserAsync());
        var second = await app.SignedInClientAsync(await app.CreateUserAsync());

        var ofFirst = await first.CreateBoardAsync("First");
        var ofSecond = await second.CreateBoardAsync("Second");

        Assert.Equal([ofFirst], await first.ListBoardsAsync());
        Assert.Equal([ofSecond], await second.ListBoardsAsync());
    }

    [Fact]
    public async Task A_non_Member_and_a_Board_that_does_not_exist_get_the_same_not_found()
    {
        var owner = await app.SignedInClientAsync(await app.CreateUserAsync());
        var outsider = await app.SignedInClientAsync(await app.CreateUserAsync());
        var board = await owner.CreateBoardAsync();

        var notMine = await outsider.GetAsync($"/api/boards/{board.Id}", Ct);
        var noSuchBoard = await outsider.GetAsync($"/api/boards/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, notMine.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, noSuchBoard.StatusCode);
        Assert.Equal(await noSuchBoard.DetailAsync(), await notMine.DetailAsync());
    }

    [Fact]
    public async Task A_Deleted_board_is_gone_from_the_overview_and_not_found_even_by_its_Owner()
    {
        var owner = await app.SignedInClientAsync(await app.CreateUserAsync());
        var board = await owner.CreateBoardAsync();

        (await owner.DeleteBoardAsync(board.Id)).EnsureSuccessStatusCode();

        Assert.Empty(await owner.ListBoardsAsync());
        var response = await owner.GetAsync($"/api/boards/{board.Id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(201)]
    public async Task A_Board_name_that_is_empty_or_too_long_is_refused(object? nameOrLength)
    {
        var name = nameOrLength is int length ? new string('a', length) : (string?)nameOrLength;
        var client = await app.SignedInClientAsync(await app.CreateUserAsync());

        var response = await client.PostBoardAsync(name);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(Names.Problem(name), await response.DetailAsync());
        Assert.Empty(await client.ListBoardsAsync());
    }

    [Fact]
    public async Task A_Board_name_of_200_characters_is_accepted()
    {
        var client = await app.SignedInClientAsync(await app.CreateUserAsync());

        var board = await client.CreateBoardAsync(new string('a', 200));

        Assert.Equal(200, (await client.GetBoardAsync(board.Id)).Name.Length);
    }
}
