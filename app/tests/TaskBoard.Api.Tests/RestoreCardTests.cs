using System.Net;
using TaskBoard.Shared.Api;
using static TaskBoard.Api.Tests.BoardSteps;

namespace TaskBoard.Api.Tests;

/// <summary>Removing a card archives it: any member of the board sees it there and restores it.</summary>
public class RestoreCardTests(TaskBoardApp app)
{
    [Fact]
    public async Task A_member_sees_a_removed_card_and_restores_it_to_the_bottom_of_its_list()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        using var member = await app.JoinAsync(board);
        await NewListAsync(owner, board, "Ideas");
        var list = await NewListAsync(owner, board, "To do");
        await NewListAsync(owner, board, "Done");
        var first = await NewCardAsync(owner, board, list, "First");
        await NewCardAsync(owner, board, list, "Second");
        await RemoveAsync(owner, board, first);
        Assert.Equal([new ArchivedCard(first, "First", "To do")], await ArchivedAsync(member, board));

        var answer = await RestoreAsync(member, board, first);

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Equal(["Ideas: ", "To do: Second, First", "Done: "], await ShownAsync(owner, board));
        Assert.Empty(await ArchivedAsync(member, board));
    }

    [Fact]
    public async Task The_removed_cards_show_the_last_removed_first()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var list = await NewListAsync(owner, board, "To do");
        var one = await NewCardAsync(owner, board, list, "One");
        var two = await NewCardAsync(owner, board, list, "Two");
        var three = await NewCardAsync(owner, board, list, "Three");

        await RemoveAsync(owner, board, two);
        await RemoveAsync(owner, board, three);
        await RemoveAsync(owner, board, one);

        Assert.Equal(["One", "Three", "Two"], (await ArchivedAsync(owner, board)).Select(card => card.Title));
    }

    [Fact]
    public async Task A_card_whose_list_was_removed_goes_to_the_bottom_of_the_first_list()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        await NewListAsync(owner, board, "Later");
        var first = await NewListAsync(owner, board, "First");
        await ChangeAsync(owner, HttpMethod.Post, ApiRoutes.ListMove(board, first), new MoveListRequest(-1));
        await NewCardAsync(owner, board, first, "Here");
        var gone = await NewListAsync(owner, board, "Gone");
        var card = await NewCardAsync(owner, board, gone, "Card");
        await RemoveAsync(owner, board, card);
        await RemoveListAsync(owner, board, gone);
        Assert.Equal([new ArchivedCard(card, "Card", "First")], await ArchivedAsync(owner, board));

        var answer = await RestoreAsync(owner, board, card);

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Equal(["First: Here, Card", "Later: "], await ShownAsync(owner, board));
    }

    [Fact]
    public async Task A_board_with_no_list_asks_for_one_before_it_restores()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var gone = await NewListAsync(owner, board, "Gone");
        var card = await NewCardAsync(owner, board, gone, "Card");
        await RemoveAsync(owner, board, card);
        await RemoveListAsync(owner, board, gone);
        Assert.Equal([new ArchivedCard(card, "Card", null)], await ArchivedAsync(owner, board));

        var refused = await RestoreAsync(owner, board, card);

        Assert.Equal(
            (HttpStatusCode.Conflict, "This board has no lists. Add a list first."),
            (refused.StatusCode, await ReasonAsync(refused)));

        await NewListAsync(owner, board, "New");
        var answer = await RestoreAsync(owner, board, card);

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Equal(["New: Card"], await ShownAsync(owner, board));
    }

    [Fact]
    public async Task A_restore_of_a_card_that_is_on_the_board_again_changes_nothing()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var list = await NewListAsync(owner, board, "To do");
        var card = await NewCardAsync(owner, board, list, "Restored");
        await RemoveAsync(owner, board, card);
        await RestoreAsync(owner, board, card);
        await NewCardAsync(owner, board, list, "Added later");
        var before = await owner.ReadAsync<CardDetails>(ApiRoutes.Card(board, card));

        var again = await RestoreAsync(owner, board, card);

        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal(["To do: Restored, Added later"], await ShownAsync(owner, board));
        Assert.Equal(before.Version, (await owner.ReadAsync<CardDetails>(ApiRoutes.Card(board, card))).Version);
    }

    [Fact]
    public async Task Only_a_member_of_its_board_sees_or_restores_a_removed_card()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var list = await NewListAsync(owner, board, "To do");
        var card = await NewCardAsync(owner, board, list, "Theirs");
        await RemoveAsync(owner, board, card);
        using var stranger = await app.SignInNewUserAsync();
        var own = await NewBoardAsync(stranger);
        await NewListAsync(stranger, own, "Mine");

        HttpResponseMessage[] answers =
        [
            await stranger.GetAsync(ApiRoutes.ArchivedCards(board)),
            await RestoreAsync(stranger, board, card),
            // Through a board of their own, which the card is not on.
            await RestoreAsync(stranger, own, card),
            await RestoreAsync(owner, board, Guid.NewGuid()),
        ];
        var forged = await owner.SendAsync(HttpMethod.Post, ApiRoutes.CardRestore(board, card), token: "forged");

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        Assert.Empty(await ArchivedAsync(stranger, own));
        Assert.Equal([new ArchivedCard(card, "Theirs", "To do")], await ArchivedAsync(owner, board));
    }

    [Fact]
    public async Task A_restore_while_its_list_is_removed_leaves_the_card_on_the_board()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        await NewListAsync(owner, board, "Stays");
        var token = await owner.TokenAsync();

        for (var round = 1; round <= 8; round++)
        {
            var list = await NewListAsync(owner, board, $"Round {round}");
            var card = await NewCardAsync(owner, board, list, $"Card {round}");
            await RemoveAsync(owner, board, card);

            var restoring = owner.SendAsync(HttpMethod.Post, ApiRoutes.CardRestore(board, card), token: token);
            var removing = owner.SendAsync(HttpMethod.Delete, ApiRoutes.List(board, list), token: token);
            await Task.WhenAll(restoring, removing);

            Assert.Equal(HttpStatusCode.NoContent, (await restoring).StatusCode);
            var shown = (await owner.ReadAsync<BoardDetails>(ApiRoutes.Board(board))).Lists
                .SelectMany(l => l.Cards).Select(c => c.Title);
            Assert.Contains($"Card {round}", shown);
        }
    }

    private static async Task RemoveListAsync(Browser user, Guid board, Guid list)
    {
        var answer = await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.List(board, list));
        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
    }

    private static async Task RemoveAsync(Browser user, Guid board, Guid card)
    {
        var answer = await ChangeAsync(user, HttpMethod.Delete, ApiRoutes.Card(board, card));
        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
    }

    private static Task<HttpResponseMessage> RestoreAsync(Browser user, Guid board, Guid card) =>
        user.PostAsync(ApiRoutes.CardRestore(board, card));

    private static Task<ArchivedCard[]> ArchivedAsync(Browser user, Guid board) =>
        user.ReadAsync<ArchivedCard[]>(ApiRoutes.ArchivedCards(board));
}
