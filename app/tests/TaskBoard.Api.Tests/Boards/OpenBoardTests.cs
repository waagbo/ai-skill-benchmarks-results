using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Domain;

namespace TaskBoard.Api.Tests.Boards;

public sealed class OpenBoardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData(Seed.Alice)]
    [InlineData(Seed.Bob)]
    public async Task A_member_reads_the_lists_and_their_cards_in_order(string email)
    {
        var session = await app.SignInAsync(email);

        var board = await session.SeededBoardAsync();

        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal(
            ["Write the redirect map", "Choose an analytics tool", "Collect customer quotes"],
            board.Lists[0].Cards.Select(c => c.Title));
        Assert.Equal(
            ["Design the pricing page", "Move the blog to the new CMS"],
            board.Lists[1].Cards.Select(c => c.Title));
    }

    [Fact]
    public async Task A_card_comes_with_what_its_face_shows()
    {
        var alice = await app.SignInAsync(Seed.Alice);

        var board = await alice.SeededBoardAsync();
        var card = board.Lists[1].Cards[1];

        Assert.Equal(
            ["Development", "Content"],
            card.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name));
        Assert.Equal(
            ["Alice Berg", "Bob Lind"],
            card.AssigneeIds.Select(id => board.Members.Single(m => m.UserId == id).Name));
        Assert.NotNull(card.DueDate);
        Assert.Equal(new ChecklistProgress(6, 9), ChecklistProgress.Of(card.Checklist.Select(i => i.IsDone)));
    }

    [Fact]
    public async Task A_non_member_gets_the_same_answer_as_for_a_board_that_does_not_exist()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var carol = await app.SignInAsync(Seed.Carol);
        var board = await alice.SeededBoardAsync();

        var existing = await carol.GetAsync($"/api/boards/{board.Id}");
        var unknown = await carol.GetAsync($"/api/boards/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, existing.StatusCode);
        Assert.Equal(unknown.StatusCode, existing.StatusCode);
        Assert.Equal(await unknown.Content.ReadAsStringAsync(), await existing.Content.ReadAsStringAsync());
    }
}
