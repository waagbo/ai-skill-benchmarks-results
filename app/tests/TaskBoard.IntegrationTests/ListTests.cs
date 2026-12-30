using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public class ListTests(PostgresFixture postgres) : ApiTest(postgres)
{
    private async Task<string[]> Names() => (await Reload()).Lists.Select(l => l.Name).ToArray();

    [Fact]
    public async Task A_new_list_goes_last_and_can_be_renamed()
    {
        await Expect(HttpStatusCode.NoContent,
            Bob.PostAsJsonAsync($"{BoardUrl}/lists", new CreateListRequest("  Blocked "), Cancel));
        await Expect(HttpStatusCode.NoContent,
            Bob.PutAsJsonAsync($"{BoardUrl}/lists/{List("Backlog").Id}", new RenameListRequest("Ideas"), Cancel));

        Assert.Equal(["Ideas", "In progress", "Review", "Done", "Blocked"], await Names());
    }

    [Theory]
    [InlineData("Done", 0, "Done,Backlog,In progress,Review")]
    [InlineData("Backlog", 2, "In progress,Review,Backlog,Done")]
    [InlineData("Review", 99, "Backlog,In progress,Done,Review")]
    public async Task A_list_can_be_moved(string list, int index, string expected)
    {
        await Expect(HttpStatusCode.NoContent, Alice.PutAsJsonAsync(
            $"{BoardUrl}/lists/{List(list).Id}/position", new MoveListRequest(index), Cancel));

        Assert.Equal(expected.Split(','), await Names());
    }

    [Theory]
    [InlineData("")]
    [InlineData("    ")]
    public async Task A_list_or_board_needs_a_name(string name)
    {
        await Expect(HttpStatusCode.BadRequest,
            Alice.PostAsJsonAsync($"{BoardUrl}/lists", new CreateListRequest(name), Cancel));
        await Expect(HttpStatusCode.BadRequest,
            Alice.PutAsJsonAsync($"{BoardUrl}/lists/{List("Done").Id}", new RenameListRequest(name), Cancel));
        await Expect(HttpStatusCode.BadRequest, Alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name), Cancel));
    }

    [Fact]
    public async Task Names_and_titles_have_a_longest_length()
    {
        await Expect(HttpStatusCode.BadRequest, Alice.PostAsJsonAsync(
            "/api/boards", new CreateBoardRequest(new string('x', Limits.BoardName + 1)), Cancel));
        await Expect(HttpStatusCode.BadRequest, Alice.PostAsJsonAsync(
            $"{BoardUrl}/lists", new CreateListRequest(new string('x', Limits.ListName + 1)), Cancel));
        await Expect(HttpStatusCode.BadRequest, Alice.PostAsJsonAsync($"{BoardUrl}/lists/{List("Done").Id}/cards",
            new CreateCardRequest(new string('x', Limits.CardTitle + 1)), Cancel));
    }

    [Fact]
    public async Task A_missing_field_is_a_bad_request_and_not_a_crash()
    {
        await Expect(HttpStatusCode.BadRequest, Alice.PostAsJsonAsync($"{BoardUrl}/lists", new { }, Cancel));
        await Expect(HttpStatusCode.BadRequest,
            Alice.PostAsJsonAsync($"{BoardUrl}/lists", new { Name = (string?)null }, Cancel));
    }
}
