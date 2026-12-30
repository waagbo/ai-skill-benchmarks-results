using System.Net;
using System.Net.Http.Json;
using TaskBoard.Data.Tests;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class ListTests(PostgresFixture postgres) : ServerTest(postgres)
{
    [Fact]
    public async Task A_new_list_goes_to_the_end()
    {
        var response = await Bob.PostAsJsonAsync(Url("lists"), new CreateListRequest(" Blocked "), Cancel);

        await AssertStatusAsync(HttpStatusCode.Created, response);
        Assert.Equal(["Backlog", "In progress", "Review", "Done", "Blocked"], await NamesAsync());
    }

    [Fact]
    public async Task A_list_can_be_renamed()
    {
        var done = await ListAsync("Done");

        var response = await Bob.PutAsJsonAsync(Url($"lists/{done.Id}"), new RenameListRequest("Shipped"), Cancel);

        await AssertStatusAsync(HttpStatusCode.NoContent, response);
        Assert.Equal(["Backlog", "In progress", "Review", "Shipped"], await NamesAsync());
    }

    [Theory]
    [InlineData("Done", "Backlog", "Done, Backlog, In progress, Review")]
    [InlineData("Backlog", "Done", "In progress, Review, Backlog, Done")]
    [InlineData("In progress", null, "Backlog, Review, Done, In progress")]
    [InlineData("Review", "Review", "Backlog, In progress, Review, Done")]
    public async Task A_list_can_be_moved(string moved, string? before, string expected)
    {
        var list = await ListAsync(moved);
        var request = new MoveListRequest(before is null ? null : (await ListAsync(before)).Id);

        var response = await Bob.PutAsJsonAsync(Url($"lists/{list.Id}/position"), request, Cancel);

        await AssertStatusAsync(HttpStatusCode.NoContent, response);
        Assert.Equal(expected.Split(", "), await NamesAsync());
    }

    [Fact]
    public async Task A_list_needs_a_name()
    {
        var response = await Alice.PostAsJsonAsync(Url("lists"), new CreateListRequest("  "), Cancel);

        await AssertStatusAsync(HttpStatusCode.BadRequest, response);
        Assert.Equal(4, (await BoardAsync()).Lists.Count);
    }

    private async Task<IEnumerable<string>> NamesAsync() => (await BoardAsync()).Lists.Select(l => l.Name);
}
