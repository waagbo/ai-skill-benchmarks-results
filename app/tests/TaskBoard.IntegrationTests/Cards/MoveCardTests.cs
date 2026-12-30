using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Cards;

// The tests share one board, so each moves cards between lists it added itself.
public class MoveCardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_card_moved_to_another_list_lands_before_the_named_card_and_gets_a_new_version()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();
        var from = await alice.AddListAsync(board.Id, titles: "A B");
        var to = await alice.AddListAsync(board.Id, titles: "X Y");
        var card = from.Cards[0];
        var version = await VersionAsync(alice, board, card.Id);

        using var response = await MoveAsync(alice, board, card.Id, new(from.Id, to.Id, to.Cards[1].Id));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertCardsAsync(alice, board, (from, "B"), (to, "X A Y"));
        Assert.NotEqual(version, await VersionAsync(alice, board, card.Id));
    }

    [Fact]
    public async Task A_card_can_be_moved_into_an_empty_list()
    {
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var board = await bob.ReadSeededBoardAsync();
        var from = await bob.AddListAsync(board.Id, titles: "A B");
        var to = await bob.AddListAsync(board.Id, titles: "");

        using var response = await MoveAsync(bob, board, from.Cards[1].Id, new(from.Id, to.Id, null));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertCardsAsync(bob, board, (from, "A"), (to, "B"));
    }

    [Fact]
    public async Task Reordering_within_a_list_keeps_the_version()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();
        var list = await alice.AddListAsync(board.Id, titles: "A B C");
        var card = list.Cards[2];
        var version = await VersionAsync(alice, board, card.Id);

        using var response = await MoveAsync(alice, board, card.Id, new(list.Id, list.Id, list.Cards[0].Id));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertCardsAsync(alice, board, (list, "C A B"));
        Assert.Equal(version, await VersionAsync(alice, board, card.Id));
    }

    [Fact]
    public async Task A_card_goes_to_the_end_if_the_card_to_place_it_before_has_left_the_list()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();
        var from = await alice.AddListAsync(board.Id, titles: "A");
        var to = await alice.AddListAsync(board.Id, titles: "X Y");
        var elsewhere = await alice.AddListAsync(board.Id, titles: "Z");

        using var response = await MoveAsync(
            alice, board, from.Cards[0].Id, new(from.Id, to.Id, elsewhere.Cards[0].Id));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertCardsAsync(alice, board, (to, "X Y A"), (elsewhere, "Z"));
    }

    [Fact]
    public async Task A_card_that_someone_else_has_moved_to_another_list_is_not_moved_back()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var board = await alice.ReadSeededBoardAsync();
        var seen = await alice.AddListAsync(board.Id, titles: "A B");
        var bobs = await alice.AddListAsync(board.Id, titles: "");
        var alices = await alice.AddListAsync(board.Id, titles: "");
        var card = seen.Cards[0].Id;

        using var first = await MoveAsync(bob, board, card, new(seen.Id, bobs.Id, null));
        using var other = await MoveAsync(alice, board, card, new(seen.Id, alices.Id, null));
        using var within = await MoveAsync(alice, board, card, new(seen.Id, seen.Id, null));

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, other.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, within.StatusCode);
        await AssertCardsAsync(alice, board, (seen, "B"), (bobs, "A"), (alices, ""));
    }

    [Fact]
    public async Task A_card_cannot_be_moved_into_a_removed_list()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();
        var from = await alice.AddListAsync(board.Id, titles: "A");
        var gone = await alice.AddListAsync(board.Id, titles: "");
        using var removed = await alice.SendAsync(HttpMethod.Delete, ApiRoutes.ListById(board.Id, gone.Id));
        Assert.True(removed.IsSuccessStatusCode);

        using var response = await MoveAsync(alice, board, from.Cards[0].Id, new(from.Id, gone.Id, null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await AssertCardsAsync(alice, board, (from, "A"));
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_cannot_move_a_card()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var board = await alice.ReadSeededBoardAsync();
        var list = await alice.AddListAsync(board.Id, titles: "A B");

        using var response = await MoveAsync(carol, board, list.Cards[1].Id, new(list.Id, list.Id, list.Cards[0].Id));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertCardsAsync(alice, board, (list, "A B"));
    }

    // Both saw the card in the same list, so whichever move comes second is out of date.
    [Fact]
    public async Task Of_two_simultaneous_moves_of_one_card_one_is_made_and_the_other_refused()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var board = await alice.ReadSeededBoardAsync();
        var from = await alice.AddListAsync(board.Id, titles: "A");
        var left = await alice.AddListAsync(board.Id, titles: "X");
        var right = await alice.AddListAsync(board.Id, titles: "Y");

        for (var round = 0; round < 5; round++)
        {
            var moves = await Task.WhenAll(
                MoveAsync(alice, board, from.Cards[0].Id, new(from.Id, left.Id, null)),
                MoveAsync(bob, board, from.Cards[0].Id, new(from.Id, right.Id, null)));

            Assert.Equal(
                [HttpStatusCode.NoContent, HttpStatusCode.Conflict],
                moves.Select(move => move.StatusCode).Order());
            var (winner, loser) = moves[0].IsSuccessStatusCode ? (left, right) : (right, left);
            var kept = winner.Cards[0].Title;
            await AssertCardsAsync(alice, board, (from, ""), (winner, $"{kept} A"), (loser, loser.Cards[0].Title));
            using var back = await MoveAsync(alice, board, from.Cards[0].Id, new(winner.Id, from.Id, null));
            Assert.Equal(HttpStatusCode.NoContent, back.StatusCode);
        }
    }

    private static Task<HttpResponseMessage> MoveAsync(
        Browser member, BoardDetails board, Guid cardId, MoveCardRequest request) =>
        member.PostAsync(ApiRoutes.CardMoveById(board.Id, cardId), request);

    private static async Task<int> VersionAsync(Browser member, BoardDetails board, Guid cardId) =>
        (await member.GetJsonAsync<CardDetails>(ApiRoutes.CardById(board.Id, cardId)))!.Version;

    /// <summary>What a reload shows in those lists.</summary>
    private static async Task AssertCardsAsync(
        Browser member, BoardDetails board, params (ListDetails List, string Titles)[] expected)
    {
        var stored = (await member.GetJsonAsync<BoardDetails>(ApiRoutes.BoardById(board.Id)))!;
        Assert.Equal(
            expected.Select(list => list.Titles),
            expected.Select(list => string.Join(
                ' ', stored.Lists.Single(other => other.Id == list.List.Id).Cards.Select(card => card.Title))));
    }
}
