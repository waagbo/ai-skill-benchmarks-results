using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Lists;

namespace TaskBoard.Api.Tests.Cards;

public sealed class ArchiveCardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData(Seed.Alice)]
    [InlineData(Seed.Bob)]
    public async Task A_member_removes_a_card_from_the_board(string email)
    {
        var session = await app.SignInAsync(email);
        var (board, list, card) = await session.NewCardAsync();

        var response = await session.ArchiveCardAsync(board.Id, card.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await session.BoardAsync(board.Id);
        Assert.DoesNotContain(after.Lists.SelectMany(l => l.Cards), c => c.Id == card.Id);
    }

    [Fact]
    public async Task Saving_a_card_that_was_archived_in_the_meantime_is_refused()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, asAliceReadIt) = await alice.NewCardAsync();
        (await bob.ArchiveCardAsync(board.Id, asAliceReadIt.Id)).EnsureSuccessStatusCode();

        var response = await alice.SaveCardAsync(board.Id, asAliceReadIt.Id,
            list.Unchanged(asAliceReadIt) with { Title = "Alice's title" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Moving_a_card_that_was_archived_in_the_meantime_is_refused()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, card) = await alice.NewCardAsync();
        (await bob.ArchiveCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();

        var response = await alice.PostAsync(
            $"/api/boards/{board.Id}/cards/{card.Id}/move", new MoveCardRequest(board.Lists[1].Id, null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var archived = (await alice.ArchivedCardsAsync(board.Id)).Single(c => c.Id == card.Id);
        Assert.Equal(list.Id, archived.ListId);
    }

    [Fact]
    public async Task Archived_cards_do_not_stop_their_list_from_being_removed()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.ListWithOneCardAsync();
        (await alice.ArchiveCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();

        var response = await alice.DeleteAsync($"/api/boards/{board.Id}/lists/{list.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task A_non_member_cannot_archive_a_card()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var carol = await app.SignInAsync(Seed.Carol);
        var (board, _, card) = await alice.NewCardAsync();
        var own = await carol.CreateBoardAsync("Carol's");

        var onOthersBoard = await carol.ArchiveCardAsync(board.Id, card.Id);
        var throughOwnBoard = await carol.ArchiveCardAsync(own.Id, card.Id);

        Assert.Equal(HttpStatusCode.NotFound, onOthersBoard.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.Equal(card.Version, (await alice.FindCardAsync(board.Id, card.Id)).Card.Version);
    }

    [Fact]
    public async Task Any_member_sees_the_boards_archived_cards()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, card) = await alice.NewCardAsync();
        (await alice.ArchiveCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();

        var archived = await bob.ArchivedCardsAsync(board.Id);

        Assert.Contains(new ArchivedCardDto(card.Id, card.Title, list.Id, list.Name, ListRemoved: false), archived);
        Assert.DoesNotContain(archived, c => c.Id == list.Cards[0].Id);
    }

    [Fact]
    public async Task A_restored_card_goes_to_the_bottom_of_its_list_with_its_content_intact()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var board = await alice.SeededBoardAsync();
        // "Move the blog to the new CMS" has Labels, a Due Date, a Checklist and two Assignees; put a Card below it.
        var list = board.Lists[1];
        var card = list.Cards[1];
        (await alice.AddCardAsync(board.Id, list.Id, "Added below")).EnsureSuccessStatusCode();
        (await alice.ArchiveCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();

        // A List named for a Card whose own List is still there makes no difference.
        var response = await bob.RestoreCardAsync(board.Id, card.Id, board.Lists[3].Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var (restoredTo, restored) = await alice.FindCardAsync(board.Id, card.Id);
        Assert.Equal(list.Id, restoredTo.Id);
        Assert.Equal(card.Id, restoredTo.Cards[^1].Id);
        Assert.Equal((card.Title, card.Description, card.DueDate), (restored.Title, restored.Description, restored.DueDate));
        Assert.Equal(card.LabelIds, restored.LabelIds);
        Assert.Equal(card.AssigneeIds, restored.AssigneeIds);
        Assert.Equal(card.Checklist, restored.Checklist);
        Assert.DoesNotContain(await alice.ArchivedCardsAsync(board.Id), c => c.Id == card.Id);
    }

    [Fact]
    public async Task A_card_whose_list_was_removed_is_restored_to_a_list_the_member_picks()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.ListWithOneCardAsync();
        (await alice.PostAsync($"/api/boards/{board.Id}/lists", new ListNameRequest("Other"))).EnsureSuccessStatusCode();
        var other = (await alice.BoardAsync(board.Id)).Lists[1];
        (await alice.ArchiveCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();
        (await alice.DeleteAsync($"/api/boards/{board.Id}/lists/{list.Id}")).EnsureSuccessStatusCode();

        Assert.True(Assert.Single(await alice.ArchivedCardsAsync(board.Id)).ListRemoved);
        var withoutList = await alice.RestoreCardAsync(board.Id, card.Id);
        var toRemovedList = await alice.RestoreCardAsync(board.Id, card.Id, list.Id);
        var (othersBoard, _, _) = await alice.ListWithOneCardAsync();
        var toOtherBoard = await alice.RestoreCardAsync(board.Id, card.Id, othersBoard.Lists[0].Id);

        Assert.Equal(HttpStatusCode.Conflict, withoutList.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, toRemovedList.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, toOtherBoard.StatusCode);
        Assert.Single(await alice.ArchivedCardsAsync(board.Id));

        var response = await alice.RestoreCardAsync(board.Id, card.Id, other.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(other.Id, (await alice.FindCardAsync(board.Id, card.Id)).List.Id);
    }

    [Fact]
    public async Task A_save_from_before_a_card_was_archived_and_restored_is_refused()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.NewCardAsync();
        (await alice.ArchiveCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();
        (await alice.RestoreCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();

        var response = await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { Title = "Old" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A_non_member_cannot_see_or_restore_archived_cards()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var carol = await app.SignInAsync(Seed.Carol);
        var (board, _, card) = await alice.NewCardAsync();
        var own = await carol.CreateBoardAsync("Carol's too");
        (await alice.ArchiveCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();

        var seeing = await carol.GetAsync($"/api/boards/{board.Id}/archived-cards");
        var restoring = await carol.RestoreCardAsync(board.Id, card.Id);
        var throughOwnBoard = await carol.RestoreCardAsync(own.Id, card.Id);

        Assert.Equal(HttpStatusCode.NotFound, seeing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, restoring.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.Empty(await carol.ArchivedCardsAsync(own.Id));
    }
}
