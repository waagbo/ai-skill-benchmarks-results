using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class BoardReadTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    [Fact]
    public async Task A_member_gets_lists_and_cards_in_order_with_everything_they_show()
    {
        await using var app = NewApp();
        var bob = await app.SignInAsync("bob@example.test");

        var board = await bob.SeededBoardAsync();

        Assert.Equal("Website relaunch", board.Name);
        Assert.False(board.IsOwner);
        Assert.Equal(["Alice Berg True", "Bob Lind False"], board.Members.Select(m => $"{m.DisplayName} {m.IsOwner}"));
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], board.Labels.Select(l => l.Name));
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal(["Design the pricing page", "Move the blog to the new CMS"], board.Titles("In progress"));
        var card = board.Card("Move the blog to the new CMS");
        Assert.Equal(board.List("In progress").Id, card.ListId);
        Assert.Equal(["Development", "Content"], card.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name));
        Assert.Equal(["Alice Berg", "Bob Lind"], card.AssigneeIds.Select(id => board.Members.Single(m => m.UserId == id).DisplayName));
        Assert.Equal((6, 9), (card.Checklist.Count(i => i.IsDone), card.Checklist.Length));
        Assert.Equal("Export the old posts", card.Checklist[0].Text);
    }

    [Theory]
    [InlineData("carol@example.test", false)]
    [InlineData("alice@example.test", true)]
    public async Task A_board_that_is_not_yours_looks_the_same_as_one_that_does_not_exist(string email, bool unknownId)
    {
        await using var app = NewApp();
        var boardId = unknownId ? Guid.NewGuid() : (await (await app.SignInAsync("alice@example.test")).SeededBoardAsync()).Id;
        var client = await app.SignInAsync(email);

        var response = await client.GetAsync($"/api/boards/{boardId}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
