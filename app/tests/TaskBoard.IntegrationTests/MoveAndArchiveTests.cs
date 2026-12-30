using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class MoveAndArchiveTests(PostgresServer postgres)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private async Task<(Team Team, Guid Backlog, Guid Done, Guid A, Guid B, Guid C)> BoardAsync()
    {
        var team = await Team.CreateAsync(postgres);
        var backlog = await team.CreateListAsync("Backlog");
        var done = await team.CreateListAsync("Done");
        return (team, backlog, done,
            await team.CreateCardAsync(backlog, "A"), await team.CreateCardAsync(backlog, "B"), await team.CreateCardAsync(backlog, "C"));
    }

    private static async Task<HttpResponseMessage> MoveAsync(Team team, Guid card, Guid list, Guid? before, int? version = null) =>
        await team.Bob.PostAsync($"{team.Url}/cards/{card}/move",
            new MoveCardRequest(Guid.NewGuid(), version ?? (await team.CardAsync(card)).Version, list, before));

    private static async Task<List<ArchivedCardDto>> ArchiveAsync(Team team) =>
        (await team.Bob.GetFromJsonAsync<List<ArchivedCardDto>>($"{team.Url}/archive", Cancel))!;

    [Fact]
    public async Task A_dragged_card_moves_within_its_list_and_between_lists()
    {
        var (team, backlog, done, a, b, c) = await BoardAsync();
        await using var _ = team;

        await (await MoveAsync(team, c, backlog, a)).AssertDoneAsync();
        Assert.Equal("Backlog: C, A, B | Done:", await team.PictureAsync());

        await (await MoveAsync(team, c, backlog, null)).AssertDoneAsync();
        Assert.Equal("Backlog: A, B, C | Done:", await team.PictureAsync());

        await (await MoveAsync(team, b, done, null)).AssertDoneAsync();
        await (await MoveAsync(team, a, done, b)).AssertDoneAsync();
        Assert.Equal("Backlog: C | Done: A, B", await team.PictureAsync());
    }

    [Fact]
    public async Task Dragging_a_card_that_someone_else_changed_is_refused()
    {
        var (team, backlog, done, a, _, _) = await BoardAsync();
        await using var __ = team;
        var seen = (await team.CardAsync(a)).Version;
        await (await team.SaveAsync(a, await team.EditAsync(a, r => r with { Title = "A2" }))).AssertDoneAsync();

        var response = await MoveAsync(team, a, done, null, seen);

        await response.AssertRefusedAsync(HttpStatusCode.Conflict, "card_changed");
        Assert.Equal("Backlog: A2, B, C | Done:", await team.PictureAsync());
    }

    [Fact]
    public async Task Removing_a_card_archives_it_even_when_it_has_changed()
    {
        var (team, _, _, a, b, _) = await BoardAsync();
        await using var __ = team;
        await (await team.SaveAsync(a, await team.EditAsync(a, r => r with { Title = "A2" }))).AssertDoneAsync();
        var stale = await team.EditAsync(b);

        await (await team.Alice.RemoveAsync($"{team.Url}/cards/{a}")).AssertDoneAsync();
        await (await team.Alice.RemoveAsync($"{team.Url}/cards/{a}")).AssertDoneAsync();
        // The archive lists the card removed last first.
        team.App.Clock.Advance(TimeSpan.FromSeconds(1));
        await (await team.Alice.RemoveAsync($"{team.Url}/cards/{b}")).AssertDoneAsync();

        Assert.Equal("Backlog: C | Done:", await team.PictureAsync());
        Assert.Equal([new ArchivedCardDto(b, "B", "Backlog"), new ArchivedCardDto(a, "A2", "Backlog")], await ArchiveAsync(team));
        // Removing is a change too: a save from before is refused.
        await (await team.SaveAsync(b, stale)).AssertRefusedAsync(HttpStatusCode.Conflict, "card_changed");
    }

    [Fact]
    public async Task A_restored_card_goes_to_the_bottom_of_its_list()
    {
        var (team, _, _, a, _, _) = await BoardAsync();
        await using var __ = team;
        await (await team.Alice.RemoveAsync($"{team.Url}/cards/{a}")).AssertDoneAsync();

        await (await team.Bob.PostAsync($"{team.Url}/cards/{a}/restore")).AssertDoneAsync();
        await (await team.Bob.PostAsync($"{team.Url}/cards/{a}/restore")).AssertDoneAsync();

        Assert.Equal("Backlog: B, C, A | Done:", await team.PictureAsync());
        Assert.Empty(await ArchiveAsync(team));
    }

    [Fact]
    public async Task A_restored_card_whose_list_was_removed_goes_to_the_first_list_or_asks_for_one()
    {
        var (team, backlog, done, a, b, c) = await BoardAsync();
        await using var __ = team;
        foreach (var card in new[] { a, b, c })
        {
            await (await team.Alice.RemoveAsync($"{team.Url}/cards/{card}")).AssertDoneAsync();
        }

        await (await team.Alice.RemoveAsync($"{team.Url}/lists/{backlog}")).AssertDoneAsync();
        await (await team.Alice.PostAsync($"{team.Url}/cards/{a}/restore")).AssertDoneAsync();
        Assert.Equal("Done: A", await team.PictureAsync());

        await (await team.Alice.RemoveAsync($"{team.Url}/cards/{a}")).AssertDoneAsync();
        await (await team.Alice.RemoveAsync($"{team.Url}/lists/{done}")).AssertDoneAsync();
        await (await team.Alice.PostAsync($"{team.Url}/cards/{a}/restore")).AssertRefusedAsync(HttpStatusCode.Conflict, "no_lists");
    }

    [Fact]
    public async Task Archived_cards_do_not_count_when_a_list_is_removed()
    {
        var (team, backlog, _, a, b, c) = await BoardAsync();
        await using var __ = team;
        foreach (var card in new[] { a, b, c })
        {
            await (await team.Alice.RemoveAsync($"{team.Url}/cards/{card}")).AssertDoneAsync();
        }

        await (await team.Alice.RemoveAsync($"{team.Url}/lists/{backlog}")).AssertDoneAsync();

        Assert.Equal("Done:", await team.PictureAsync());
    }

    [Fact]
    public async Task Dragging_into_a_removed_list_is_refused()
    {
        var (team, _, done, a, _, _) = await BoardAsync();
        await using var __ = team;
        await (await team.Alice.RemoveAsync($"{team.Url}/lists/{done}")).AssertDoneAsync();

        var response = await MoveAsync(team, a, done, null);

        await response.AssertRefusedAsync(HttpStatusCode.Conflict, "list_removed");
    }
}
