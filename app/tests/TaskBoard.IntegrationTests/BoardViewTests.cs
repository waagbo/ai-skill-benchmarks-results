using System.Net;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class BoardViewTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_member_gets_the_lists_and_cards_in_order()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());

        var board = await (await app.SignedInAsync(Clients.Bob)).RelaunchAsync();

        Assert.Equal(BoardRole.Editor, board.Role);
        Assert.Equal(["Alice Berg", "Bob Lind", "Dave Holm"], board.Members.Select(m => m.Name));
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], board.Labels.Select(l => l.Name));
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal(
            ["Write the redirect map", "Choose an analytics tool", "Collect customer quotes"],
            board.List("Backlog").Cards.Select(c => c.Title));
        var cms = board.Card("Move the blog to the new CMS");
        Assert.Equal((6, 9), (cms.ChecklistDone, cms.ChecklistTotal));
        Assert.Equal(
            ["Development", "Content"],
            cms.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name));
        Assert.Equal(["Alice Berg", "Bob Lind"], cms.AssigneeIds.Select(id => board.Members.Single(m => m.UserId == id).Name));
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_gets_404_even_with_the_real_id()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var board = await (await app.SignedInAsync(Clients.Alice)).RelaunchAsync();
        var carol = await app.SignedInAsync(Clients.Carol);

        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/boards/{board.Id}", Ct)).StatusCode);
    }
}
