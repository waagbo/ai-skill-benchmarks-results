using System.Net;
using System.Net.Http.Json;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;

namespace TaskBoard.Api.Tests.Cards;

public sealed class SaveCardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData(Seed.Alice)]
    [InlineData(Seed.Bob)]
    public async Task A_member_edits_the_title_and_description(string email)
    {
        var session = await app.SignInAsync(email);
        var (board, list, card) = await session.NewCardAsync();

        var response = await session.SaveCardAsync(board.Id, card.Id,
            list.Unchanged(card) with { Title = "  New title  ", Description = "First line\nSecond line" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = (await session.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal(("New title", "First line\nSecond line"), (saved.Title, saved.Description));
        Assert.Equal(card.Version + 1, saved.Version);
    }

    [Fact]
    public async Task Choosing_another_list_puts_the_card_at_the_bottom_of_it()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.NewCardAsync(list: 0);
        var target = board.Lists[1];

        var response = await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { ListId = target.Id });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var (newList, saved) = await alice.FindCardAsync(board.Id, card.Id);
        Assert.Equal(target.Id, newList.Id);
        Assert.Equal([.. target.Cards.Select(c => c.Id), card.Id], newList.Cards.Select(c => c.Id));
        Assert.Equal(card.Version + 1, saved.Version);
    }

    [Fact]
    public async Task With_the_list_unchanged_the_card_keeps_its_position()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.SeededBoardAsync();
        var list = board.Lists[0];
        var first = list.Cards[0];

        await alice.SaveCardAsync(board.Id, first.Id, list.Unchanged(first) with { Description = "Edited in place" });

        var after = (await alice.FindCardAsync(board.Id, first.Id)).List;
        Assert.Equal(list.Cards.Select(c => c.Id), after.Cards.Select(c => c.Id));
    }

    [Fact]
    public async Task The_version_stays_when_nothing_changes_or_only_other_cards_shift()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.SeededBoardAsync();
        var list = board.Lists[2];
        var (above, below) = (list.Cards[0], list.Cards[1]);

        // Saved as it was, then the Card above it leaves the List.
        var unchanged = await alice.SaveCardAsync(board.Id, below.Id, list.Unchanged(below));
        await alice.SaveCardAsync(board.Id, above.Id, list.Unchanged(above) with { ListId = board.Lists[3].Id });

        Assert.Equal(HttpStatusCode.NoContent, unchanged.StatusCode);
        Assert.Equal(below.Version, (await alice.FindCardAsync(board.Id, below.Id)).Card.Version);
    }

    [Theory]
    [InlineData("content")]
    [InlineData("list")]
    public async Task A_stale_save_is_refused_and_changes_nothing(string changedSince)
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, asAliceReadIt) = await alice.NewCardAsync();
        var bobs = list.Unchanged(asAliceReadIt);
        bobs = changedSince == "list" ? bobs with { ListId = board.Lists[1].Id } : bobs with { Title = "Bob's title" };
        (await bob.SaveCardAsync(board.Id, asAliceReadIt.Id, bobs)).EnsureSuccessStatusCode();
        var (listBefore, cardBefore) = await alice.FindCardAsync(board.Id, asAliceReadIt.Id);

        var response = await alice.SaveCardAsync(board.Id, asAliceReadIt.Id,
            list.Unchanged(asAliceReadIt) with { Title = "Alice's title", ListId = board.Lists[3].Id });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var (listAfter, cardAfter) = await alice.FindCardAsync(board.Id, asAliceReadIt.Id);
        Assert.Equal(
            (listBefore.Id, cardBefore.Title, cardBefore.Version),
            (listAfter.Id, cardAfter.Title, cardAfter.Version));
    }

    [Fact]
    public async Task Of_two_saves_made_at_once_from_the_same_version_only_one_is_accepted()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, card) = await alice.NewCardAsync();

        for (var round = 0; round < 10; round++)
        {
            var responses = await Task.WhenAll(
                alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { Title = $"Alice {round}" }),
                bob.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { Title = $"Bob {round}" }));

            Assert.Equal(
                [HttpStatusCode.NoContent, HttpStatusCode.Conflict],
                responses.Select(r => r.StatusCode).Order());
            card = (await alice.FindCardAsync(board.Id, card.Id)).Card;
        }
    }

    [Theory]
    [InlineData(" ", 0)]
    [InlineData("Fine", Limits.CardDescription + 1)]
    public async Task A_card_keeps_a_title_and_a_bounded_description(string title, int descriptionLength)
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.NewCardAsync();

        var response = await alice.SaveCardAsync(board.Id, card.Id,
            list.Unchanged(card) with { Title = title, Description = new string('x', descriptionLength) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(card.Version, (await alice.FindCardAsync(board.Id, card.Id)).Card.Version);
    }

    [Fact]
    public async Task A_card_cannot_be_moved_to_a_list_of_another_board()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.NewCardAsync();

        var response = await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { ListId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(list.Id, (await alice.FindCardAsync(board.Id, card.Id)).List.Id);
    }

    [Fact]
    public async Task A_non_member_cannot_save_a_card()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var carol = await app.SignInAsync(Seed.Carol);
        var (board, list, card) = await alice.NewCardAsync();
        var own = await carol.CreateBoardAsync("Carol's");
        var request = list.Unchanged(card) with { Title = "Sneaky" };

        var onOthersBoard = await carol.SaveCardAsync(board.Id, card.Id, request);
        // Nor by naming another Board's Card under a Board she is on.
        var throughOwnBoard = await carol.SaveCardAsync(own.Id, card.Id, request);

        Assert.Equal(HttpStatusCode.NotFound, onOthersBoard.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.Equal(card.Title, (await alice.FindCardAsync(board.Id, card.Id)).Card.Title);
    }
}
