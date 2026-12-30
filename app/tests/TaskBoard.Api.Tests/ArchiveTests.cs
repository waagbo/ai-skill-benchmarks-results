using System.Net;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Api.Tests;

public sealed class ArchiveTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_archived_Card_leaves_the_Board_and_is_listed_with_its_title_and_List()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Old news");
        await client.AddCardAsync(board, lists[0].Id, "Current");

        var response = await client.ArchiveCardAsync(board, card.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Current"], await client.CardTitlesAsync(board, lists[0].Id));
        Assert.Equal(
            [new ArchivedCard(card.Id, "Old news", lists[0].Id, "To do", ListRemoved: false)],
            await client.ArchivedCardsAsync(board));
    }

    [Fact]
    public async Task A_dialog_opened_before_the_Card_was_archived_cannot_save_it()
    {
        var (client, board, lists) = await NewBoardAsync();
        var opened = await client.AddCardAsync(board, lists[0].Id, "Card");

        await client.ArchiveCardAsync(board, opened.Id);
        var response = await client.PutCardAsync(board, opened with { Title = "Mine", ListId = lists[1].Id });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            [new ArchivedCard(opened.Id, "Card", lists[0].Id, "To do", ListRemoved: false)],
            await client.ArchivedCardsAsync(board));
    }

    [Fact]
    public async Task A_restored_Card_goes_to_the_bottom_of_its_old_List()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Back again");
        await client.AddCardAsync(board, lists[0].Id, "Stayed");
        await client.ArchiveCardAsync(board, card.Id);
        await client.AddCardAsync(board, lists[0].Id, "Added meanwhile");

        var response = await client.RestoreCardAsync(board, card.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Stayed", "Added meanwhile", "Back again"], await client.CardTitlesAsync(board, lists[0].Id));
        Assert.Empty(await client.ArchivedCardsAsync(board));
    }

    [Fact]
    public async Task Archiving_and_restoring_raise_the_version_so_an_older_dialog_cannot_save()
    {
        var (client, board, lists) = await NewBoardAsync();
        var opened = await client.AddCardAsync(board, lists[0].Id, "Card");

        await client.ArchiveCardAsync(board, opened.Id);
        await client.RestoreCardAsync(board, opened.Id);
        var restored = await client.GetCardAsync(board, opened.Id);
        var response = await client.PutCardAsync(board, opened with { Title = "Mine" });

        Assert.Equal(opened.Version + 2, restored.Version);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Card", (await client.GetCardAsync(board, opened.Id)).Title);
    }

    [Fact]
    public async Task A_List_with_a_Card_cannot_be_removed()
    {
        var (client, board, lists) = await NewBoardAsync();
        await client.AddCardAsync(board, lists[0].Id, "In the way");

        var response = await client.DeleteListAsync(board, lists[0].Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(ListRemoval.Refusal, await response.DetailAsync());
        Assert.Equal(["To do", "Doing"], await client.ListNamesAsync(board));
    }

    [Fact]
    public async Task A_List_with_only_Archived_cards_can_be_removed_and_they_keep_its_name()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Card");
        await client.ArchiveCardAsync(board, card.Id);

        var response = await client.DeleteListAsync(board, lists[0].Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Doing"], await client.ListNamesAsync(board));
        Assert.Equal(
            [new ArchivedCard(card.Id, "Card", lists[0].Id, "To do", ListRemoved: true)],
            await client.ArchivedCardsAsync(board));
    }

    [Fact]
    public async Task The_name_of_a_removed_List_can_be_used_again()
    {
        var (client, board, lists) = await NewBoardAsync();
        await client.DeleteListAsync(board, lists[0].Id);
        await client.DeleteListAsync(board, lists[1].Id);

        var added = await client.PostListAsync(board, "to do");
        var renamed = await client.RenameListAsync(board, (await client.AddListAsync(board, "Later")).Id, "Doing");

        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        Assert.Equal(["to do", "Doing"], await client.ListNamesAsync(board));
    }

    [Fact]
    public async Task A_removed_List_takes_no_Cards_and_no_changes()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[1].Id, "Card");
        await client.DeleteListAsync(board, lists[0].Id);

        var responses = new[]
        {
            await client.PostCardAsync(board, lists[0].Id, "New"),
            await client.PutCardAsync(board, card with { ListId = lists[0].Id }),
            await client.RenameListAsync(board, lists[0].Id, "Again"),
            await client.MoveListAsync(board, lists[0].Id, ListDirection.Right),
            await client.DeleteListAsync(board, lists[0].Id),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(["Card"], await client.CardTitlesAsync(board, lists[1].Id));
    }

    [Fact]
    public async Task When_the_old_List_has_been_removed_the_Card_goes_to_the_bottom_of_the_one_picked()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Orphan");
        await client.ArchiveCardAsync(board, card.Id);
        await client.DeleteListAsync(board, lists[0].Id);
        await client.AddCardAsync(board, lists[1].Id, "Already there");

        var unpicked = await client.RestoreCardAsync(board, card.Id);
        var response = await client.RestoreCardAsync(board, card.Id, lists[1].Id);

        Assert.Equal(HttpStatusCode.Conflict, unpicked.StatusCode);
        Assert.Equal("Its old List has been removed. Pick another List.", await unpicked.DetailAsync());
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Already there", "Orphan"], await client.CardTitlesAsync(board, lists[1].Id));
    }

    [Fact]
    public async Task While_the_old_List_is_there_the_Card_goes_back_to_it()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Card");
        await client.ArchiveCardAsync(board, card.Id);

        await client.RestoreCardAsync(board, card.Id, lists[1].Id);

        Assert.Equal(lists[0].Id, (await client.GetCardAsync(board, card.Id)).ListId);
    }

    [Fact]
    public async Task With_no_Lists_left_a_Card_waits_until_one_is_added()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Waiting");
        await client.ArchiveCardAsync(board, card.Id);
        await client.DeleteListAsync(board, lists[0].Id);
        await client.DeleteListAsync(board, lists[1].Id);

        var early = await client.RestoreCardAsync(board, card.Id);
        var intoRemoved = await client.RestoreCardAsync(board, card.Id, lists[1].Id);
        var later = await client.AddListAsync(board, "Later");
        var response = await client.RestoreCardAsync(board, card.Id, later.Id);

        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, intoRemoved.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Waiting"], await client.CardTitlesAsync(board, later.Id));
    }

    [Fact]
    public async Task A_Card_cannot_be_restored_into_another_Boards_List()
    {
        var (client, board, lists) = await NewBoardAsync();
        var (_, elsewhere) = await client.CreateBoardWithListsAsync("Elsewhere");
        var card = await client.AddCardAsync(board, lists[0].Id, "Card");
        await client.ArchiveCardAsync(board, card.Id);
        await client.DeleteListAsync(board, lists[0].Id);

        var response = await client.RestoreCardAsync(board, card.Id, elsewhere[0].Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single(await client.ArchivedCardsAsync(board));
    }

    [Fact]
    public async Task A_Member_who_is_not_the_Owner_can_do_all_of_it()
    {
        var (owner, board, lists) = await NewBoardAsync();
        var email = await app.CreateUserAsync();
        await owner.AddMemberAsync(board, email);
        var member = await app.SignedInClientAsync(email);
        var card = await member.AddCardAsync(board, lists[0].Id, "Card");

        var responses = new[]
        {
            await member.ArchiveCardAsync(board, card.Id),
            await member.RestoreCardAsync(board, card.Id),
            await member.DeleteListAsync(board, lists[1].Id),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
    }

    [Fact]
    public async Task Someone_who_is_not_a_Member_finds_nothing_to_archive_restore_or_remove()
    {
        var (owner, board, lists) = await NewBoardAsync();
        var current = await owner.AddCardAsync(board, lists[0].Id, "Current");
        var archived = await owner.AddCardAsync(board, lists[0].Id, "Archived");
        await owner.ArchiveCardAsync(board, archived.Id);
        var stranger = await app.SignedInClientAsync(await app.CreateUserAsync());

        var responses = new[]
        {
            await stranger.ArchiveCardAsync(board, current.Id),
            await stranger.RestoreCardAsync(board, archived.Id),
            await stranger.GetAsync($"/api/boards/{board}/cards/archived", Ct),
            await stranger.DeleteListAsync(board, lists[1].Id),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(["Current"], await owner.CardTitlesAsync(board, lists[0].Id));
        Assert.Single(await owner.ArchivedCardsAsync(board));
    }

    [Fact]
    public async Task Another_Boards_Cards_and_Lists_are_not_reached_through_ones_own_Board()
    {
        var (owner, board, lists) = await NewBoardAsync();
        var current = await owner.AddCardAsync(board, lists[0].Id, "Current");
        var archived = await owner.AddCardAsync(board, lists[0].Id, "Archived");
        await owner.ArchiveCardAsync(board, archived.Id);
        var (stranger, theirs, _) = await NewBoardAsync();

        var responses = new[]
        {
            await stranger.ArchiveCardAsync(theirs, current.Id),
            await stranger.RestoreCardAsync(theirs, archived.Id),
            await stranger.DeleteListAsync(theirs, lists[1].Id),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Empty(await stranger.ArchivedCardsAsync(theirs));
        Assert.Equal(["To do", "Doing"], await owner.ListNamesAsync(board));
    }

    private async Task<(HttpClient Client, Guid Board, ListView[] Lists)> NewBoardAsync()
    {
        var client = await app.SignedInClientAsync(await app.CreateUserAsync());
        var (board, lists) = await client.CreateBoardWithListsAsync("To do", "Doing");
        return (client, board, lists);
    }
}
