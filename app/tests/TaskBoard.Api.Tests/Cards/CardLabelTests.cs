using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;

namespace TaskBoard.Api.Tests.Cards;

public sealed class CardLabelTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_member_adds_and_removes_labels()
    {
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, card) = await bob.NewCardAsync();

        var added = await bob.SaveCardAsync(board.Id, card.Id,
            list.Unchanged(card) with { LabelIds = [Label(board, "Marketing"), Label(board, "Design")] });

        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
        var labelled = (await bob.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal([Label(board, "Design"), Label(board, "Marketing")], labelled.LabelIds);
        Assert.Equal(card.Version + 1, labelled.Version);

        var swapped = await bob.SaveCardAsync(board.Id, card.Id,
            list.Unchanged(labelled) with { LabelIds = [Label(board, "Marketing"), Label(board, "Research")] });

        Assert.Equal(HttpStatusCode.NoContent, swapped.StatusCode);
        var after = (await bob.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal([Label(board, "Marketing"), Label(board, "Research")], after.LabelIds);
        Assert.Equal(labelled.Version + 1, after.Version);
    }

    [Fact]
    public async Task The_same_labels_in_another_order_or_twice_are_no_change()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.NewCardAsync();
        var (design, research) = (Label(board, "Design"), Label(board, "Research"));
        (await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { LabelIds = [design, research] }))
            .EnsureSuccessStatusCode();
        var labelled = (await alice.FindCardAsync(board.Id, card.Id)).Card;

        var response = await alice.SaveCardAsync(board.Id, card.Id,
            list.Unchanged(labelled) with { LabelIds = [research, design, research] });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = (await alice.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal(labelled.Version, after.Version);
        Assert.Equal([design, research], after.LabelIds);
    }

    [Fact]
    public async Task Only_the_boards_labels_can_be_chosen()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.NewCardAsync();
        var other = await alice.CreateBoardAsync("Other");

        var response = await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with
        {
            Title = "Not applied",
            LabelIds = [Label(board, "Design"), Label(other, "Design")],
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var after = (await alice.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal((card.Title, card.Version), (after.Title, after.Version));
        Assert.Empty(after.LabelIds);
    }

    [Fact]
    public async Task A_stale_save_leaves_the_labels()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, asRead) = await alice.NewCardAsync();
        (await alice.SaveCardAsync(board.Id, asRead.Id, list.Unchanged(asRead) with { LabelIds = [Label(board, "Design")] }))
            .EnsureSuccessStatusCode();

        var response = await alice.SaveCardAsync(board.Id, asRead.Id,
            list.Unchanged(asRead) with { LabelIds = [Label(board, "Research")] });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal([Label(board, "Design")], (await alice.FindCardAsync(board.Id, asRead.Id)).Card.LabelIds);
    }

    [Fact]
    public async Task Of_two_label_changes_made_at_once_only_one_is_accepted()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, card) = await alice.NewCardAsync();
        var design = Label(board, "Design");

        // Both add the Label, then both remove it, and so on.
        for (var round = 0; round < 20; round++)
        {
            var request = list.Unchanged(card) with { LabelIds = card.LabelIds.Count == 0 ? [design] : [] };

            var responses = await Task.WhenAll(
                alice.SaveCardAsync(board.Id, card.Id, request),
                bob.SaveCardAsync(board.Id, card.Id, request));

            Assert.Equal(
                [HttpStatusCode.NoContent, HttpStatusCode.Conflict],
                responses.Select(r => r.StatusCode).Order());
            card = (await alice.FindCardAsync(board.Id, card.Id)).Card;
        }
    }

    [Fact]
    public async Task A_cards_labels_are_listed_as_on_the_reference_board()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.SeededBoardAsync();
        var names = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var cards = board.Lists.SelectMany(l => l.Cards).ToList();

        string[] On(string title) => [.. cards.Single(c => c.Title == title).LabelIds.Select(id => names[id])];

        Assert.Equal(["Development", "Content"], On("Move the blog to the new CMS"));
        Assert.Equal(["Content", "Marketing"], On("Collect customer quotes"));
        Assert.Equal(["Design", "Research"], On("Accessibility audit"));
    }

    private static Guid Label(BoardDetails board, string name) => board.Labels.Single(l => l.Name == name).Id;
}
