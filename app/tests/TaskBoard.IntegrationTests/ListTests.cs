using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class ListTests(PostgresServer postgres)
{
    [Fact]
    public async Task A_new_list_goes_to_the_right_end()
    {
        await using var team = await Team.CreateAsync(postgres);
        Assert.Empty(await team.ListsAsync());

        await team.CreateListAsync("Backlog");
        await team.CreateListAsync("  Done ");
        var again = new CreateListRequest(Guid.NewGuid(), "Review");
        await (await team.Bob.PostAsync($"{team.Url}/lists", again)).AssertDoneAsync();
        await (await team.Bob.PostAsync($"{team.Url}/lists", again)).AssertDoneAsync();

        Assert.Equal("Backlog: | Done: | Review:", await team.PictureAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task A_list_name_has_1_to_100_characters(int length)
    {
        await using var team = await Team.CreateAsync(postgres);

        var response = await team.Alice.PostAsync($"{team.Url}/lists", new CreateListRequest(Guid.NewGuid(), new string('x', length)));

        await response.AssertRefusedAsync(HttpStatusCode.BadRequest, "invalid");
    }

    [Fact]
    public async Task Members_rename_a_list()
    {
        await using var team = await Team.CreateAsync(postgres);
        var list = await team.CreateListAsync("Backlog");

        await (await team.Bob.PutAsync($"{team.Url}/lists/{list}/name", new RenameRequest(" Ideas ", "Backlog"))).AssertDoneAsync();
        await (await team.Bob.PutAsync($"{team.Url}/lists/{list}/name", new RenameRequest("Ideas", "Backlog"))).AssertDoneAsync();

        Assert.Equal("Ideas:", await team.PictureAsync());
    }

    [Fact]
    public async Task Renaming_a_list_that_someone_else_has_renamed_is_refused()
    {
        await using var team = await Team.CreateAsync(postgres);
        var list = await team.CreateListAsync("Backlog");
        await (await team.Bob.PutAsync($"{team.Url}/lists/{list}/name", new RenameRequest("Ideas", "Backlog"))).AssertDoneAsync();

        var response = await team.Alice.PutAsync($"{team.Url}/lists/{list}/name", new RenameRequest("Later", "Backlog"));

        await response.AssertRefusedAsync(HttpStatusCode.Conflict, "name_changed");
        Assert.Equal("Ideas:", await team.PictureAsync());
    }

    [Fact]
    public async Task Members_move_a_list_left_and_right()
    {
        await using var team = await Team.CreateAsync(postgres);
        await team.CreateListAsync("A");
        await team.CreateListAsync("B");
        var last = await team.CreateListAsync("C");

        await (await team.Bob.PutAsync($"{team.Url}/lists/{last}/position", new MoveListRequest(1))).AssertDoneAsync();
        await (await team.Bob.PutAsync($"{team.Url}/lists/{last}/position", new MoveListRequest(1))).AssertDoneAsync();
        Assert.Equal("A: | C: | B:", await team.PictureAsync());

        await (await team.Bob.PutAsync($"{team.Url}/lists/{last}/position", new MoveListRequest(99))).AssertDoneAsync();
        Assert.Equal("A: | B: | C:", await team.PictureAsync());
    }

    [Fact]
    public async Task Only_an_empty_list_can_be_removed()
    {
        await using var team = await Team.CreateAsync(postgres);
        var backlog = await team.CreateListAsync("Backlog");
        var done = await team.CreateListAsync("Done");
        await team.CreateCardAsync(backlog, "Write the redirect map");

        var refused = await team.Bob.RemoveAsync($"{team.Url}/lists/{backlog}");
        await (await team.Bob.RemoveAsync($"{team.Url}/lists/{done}")).AssertDoneAsync();
        await (await team.Bob.RemoveAsync($"{team.Url}/lists/{done}")).AssertDoneAsync();

        await refused.AssertRefusedAsync(HttpStatusCode.Conflict, "list_has_cards");
        Assert.Equal("Backlog: Write the redirect map", await team.PictureAsync());
    }

    [Fact]
    public async Task A_new_card_goes_to_the_bottom_of_its_list()
    {
        await using var team = await Team.CreateAsync(postgres);
        var backlog = await team.CreateListAsync("Backlog");

        await team.CreateCardAsync(backlog, "First");
        var again = new CreateCardRequest(Guid.NewGuid(), "  Second ");
        await (await team.Bob.PostAsync($"{team.Url}/lists/{backlog}/cards", again)).AssertDoneAsync();
        await (await team.Bob.PostAsync($"{team.Url}/lists/{backlog}/cards", again)).AssertDoneAsync();

        Assert.Equal("Backlog: First, Second", await team.PictureAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(201)]
    public async Task A_card_title_has_1_to_200_characters(int length)
    {
        await using var team = await Team.CreateAsync(postgres);
        var backlog = await team.CreateListAsync("Backlog");

        var response = await team.Alice.PostAsync($"{team.Url}/lists/{backlog}/cards", new CreateCardRequest(Guid.NewGuid(), new string('x', length)));

        await response.AssertRefusedAsync(HttpStatusCode.BadRequest, "invalid");
    }

    [Fact]
    public async Task Adding_a_card_to_a_removed_list_is_refused()
    {
        await using var team = await Team.CreateAsync(postgres);
        var backlog = await team.CreateListAsync("Backlog");
        await (await team.Bob.RemoveAsync($"{team.Url}/lists/{backlog}")).AssertDoneAsync();

        var response = await team.Alice.PostAsync($"{team.Url}/lists/{backlog}/cards", new CreateCardRequest(Guid.NewGuid(), "Late"));
        var rename = await team.Alice.PutAsync($"{team.Url}/lists/{backlog}/name", new RenameRequest("Ideas", "Backlog"));

        await response.AssertRefusedAsync(HttpStatusCode.Conflict, "list_removed");
        await rename.AssertRefusedAsync(HttpStatusCode.Conflict, "list_removed");
    }
}
