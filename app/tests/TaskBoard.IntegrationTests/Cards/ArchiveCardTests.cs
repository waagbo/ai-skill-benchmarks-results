using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Cards;

// Each test works on a board of its own, so that it knows every list and archived card there is.
public class ArchiveCardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task An_archived_card_leaves_its_board_and_is_listed_with_its_former_list()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.NewBoardAsync();
        var list = await alice.AddListAsync(boardId, "Doing", "A B C");

        using var response = await ArchiveAsync(alice, boardId, list.Cards[1].Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertBoardAsync(alice, boardId, "Doing: A C");
        Assert.Equal(
            [new ArchivedCard(list.Cards[1].Id, "B", "Doing")],
            await ArchivedAsync(alice, boardId));
    }

    [Fact]
    public async Task Removing_a_card_with_an_old_version_is_refused()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var boardId = await alice.SeededBoardIdAsync();
        var list = await alice.AddListAsync(boardId, "Contested", "A");
        var opened = await alice.OpenAsync(boardId, list.Cards[0].Id);
        var change = opened.ToSaveRequest();
        change.Title = "Bob's title";
        using var saved = await bob.SendAsync(HttpMethod.Put, ApiRoutes.CardById(boardId, opened.Id), change);
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);

        using var response = await alice.PostAsync(
            ApiRoutes.CardArchiveById(boardId, opened.Id), new ArchiveCardRequest(opened.Version));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Bob's title", (await alice.OpenAsync(boardId, opened.Id)).Title);
        Assert.DoesNotContain(await ArchivedAsync(alice, boardId), card => card.Id == opened.Id);
    }

    [Fact]
    public async Task A_restored_card_goes_to_the_end_of_its_former_list_as_it_was_last_saved()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.NewBoardAsync();
        await alice.AddListAsync(boardId, "To do", "X");
        var list = await alice.AddListAsync(boardId, "Doing", "A B C");
        var card = list.Cards[0].Id;
        var change = (await alice.OpenAsync(boardId, card)).ToSaveRequest();
        change.Description = "Keep me";
        change.DueDate = new DateOnly(2027, 3, 1);
        change.LabelIds = [(await alice.ReadBoardAsync(boardId)).Labels[0].Id];
        change.Checklist = [new ChecklistItemDraft { Text = "Step", IsTicked = true }];
        using var saved = await alice.SendAsync(HttpMethod.Put, ApiRoutes.CardById(boardId, card), change);
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        var before = await alice.OpenAsync(boardId, card);
        using var archived = await ArchiveAsync(alice, boardId, card);

        using var response = await RestoreAsync(alice, boardId, card);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertBoardAsync(alice, boardId, "To do: X", "Doing: B C A");
        Assert.Empty(await ArchivedAsync(alice, boardId));
        var after = await alice.OpenAsync(boardId, card);
        Assert.Equal(("Keep me", before.DueDate), (after.Description, after.DueDate));
        Assert.Equal(before.LabelIds, after.LabelIds);
        Assert.Equal(before.Checklist, after.Checklist);
        // Archiving and restoring are changes: a dialog opened before them is out of date.
        Assert.True(after.Version > before.Version);
    }

    [Fact]
    public async Task A_list_with_only_archived_cards_can_be_removed_and_they_are_restored_to_the_first_list()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.NewBoardAsync();
        await alice.AddListAsync(boardId, "First", "X");
        await alice.AddListAsync(boardId, "Second", "");
        var list = await alice.AddListAsync(boardId, "Gone", "A");
        using var archived = await ArchiveAsync(alice, boardId, list.Cards[0].Id);

        using var removed = await alice.SendAsync(HttpMethod.Delete, ApiRoutes.ListById(boardId, list.Id));

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        // The removed list is still named as the one the card came from.
        Assert.Equal([new ArchivedCard(list.Cards[0].Id, "A", "Gone")], await ArchivedAsync(alice, boardId));
        using var response = await RestoreAsync(alice, boardId, list.Cards[0].Id);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertBoardAsync(alice, boardId, "First: X A", "Second:");
    }

    [Fact]
    public async Task With_no_lists_a_card_cannot_be_restored()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.NewBoardAsync();
        var list = await alice.AddListAsync(boardId, "Only", "A");
        using var archived = await ArchiveAsync(alice, boardId, list.Cards[0].Id);
        using var removed = await alice.SendAsync(HttpMethod.Delete, ApiRoutes.ListById(boardId, list.Id));
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);

        using var response = await RestoreAsync(alice, boardId, list.Cards[0].Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Single(await ArchivedAsync(alice, boardId));
    }

    [Fact]
    public async Task A_card_that_is_no_longer_archived_is_not_restored_again()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.NewBoardAsync();
        var list = await alice.AddListAsync(boardId, "Doing", "A B");

        using var response = await RestoreAsync(alice, boardId, list.Cards[0].Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await AssertBoardAsync(alice, boardId, "Doing: A B");
    }

    [Fact]
    public async Task An_archived_card_cannot_be_opened_saved_dragged_or_removed_again()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.NewBoardAsync();
        var list = await alice.AddListAsync(boardId, "Doing", "A");
        var other = await alice.AddListAsync(boardId, "Done", "");
        var opened = await alice.OpenAsync(boardId, list.Cards[0].Id);
        using var archived = await ArchiveAsync(alice, boardId, opened.Id);
        var change = opened.ToSaveRequest();
        change.Title = "Too late";

        using var open = await alice.GetAsync(ApiRoutes.CardById(boardId, opened.Id));
        using var save = await alice.SendAsync(HttpMethod.Put, ApiRoutes.CardById(boardId, opened.Id), change);
        using var drag = await alice.PostAsync(
            ApiRoutes.CardMoveById(boardId, opened.Id), new MoveCardRequest(list.Id, other.Id, null));
        using var again = await alice.PostAsync(
            ApiRoutes.CardArchiveById(boardId, opened.Id), new ArchiveCardRequest(opened.Version));

        Assert.Equal(HttpStatusCode.NotFound, open.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, save.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, drag.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        await AssertBoardAsync(alice, boardId, "Doing:", "Done:");
        Assert.Equal("A", Assert.Single(await ArchivedAsync(alice, boardId)).Title);
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_is_refused()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var boardId = await alice.NewBoardAsync();
        var list = await alice.AddListAsync(boardId, "Doing", "A B");
        using var archived = await ArchiveAsync(alice, boardId, list.Cards[0].Id);
        var kept = await alice.OpenAsync(boardId, list.Cards[1].Id);

        using var read = await carol.GetAsync(ApiRoutes.ArchivedCardsOf(boardId));
        using var archive = await carol.PostAsync(
            ApiRoutes.CardArchiveById(boardId, kept.Id), new ArchiveCardRequest(kept.Version));
        using var restore = await RestoreAsync(carol, boardId, list.Cards[0].Id);

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, archive.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, restore.StatusCode);
        await AssertBoardAsync(alice, boardId, "Doing: B");
        Assert.Equal("A", Assert.Single(await ArchivedAsync(alice, boardId)).Title);
    }

    [Fact]
    public async Task A_card_is_reached_only_through_its_own_board()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.NewBoardAsync();
        var elsewhere = await alice.NewBoardAsync();
        var list = await alice.AddListAsync(boardId, "Doing", "A B");
        using var archived = await ArchiveAsync(alice, boardId, list.Cards[0].Id);
        var kept = await alice.OpenAsync(boardId, list.Cards[1].Id);

        using var archive = await alice.PostAsync(
            ApiRoutes.CardArchiveById(elsewhere, kept.Id), new ArchiveCardRequest(kept.Version));
        using var restore = await RestoreAsync(alice, elsewhere, list.Cards[0].Id);

        Assert.Equal(HttpStatusCode.NotFound, archive.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, restore.StatusCode);
        Assert.Empty(await ArchivedAsync(alice, elsewhere));
    }

    private static async Task<ArchivedCard[]> ArchivedAsync(Browser member, Guid boardId) =>
        (await member.GetJsonAsync<ArchivedCard[]>(ApiRoutes.ArchivedCardsOf(boardId)))!;

    /// <summary>Archives the card as it now is.</summary>
    private static async Task<HttpResponseMessage> ArchiveAsync(Browser member, Guid boardId, Guid cardId) =>
        await member.PostAsync(
            ApiRoutes.CardArchiveById(boardId, cardId),
            new ArchiveCardRequest((await member.OpenAsync(boardId, cardId)).Version));

    private static Task<HttpResponseMessage> RestoreAsync(Browser member, Guid boardId, Guid cardId) =>
        member.PostAsync(ApiRoutes.CardRestoreById(boardId, cardId));

    /// <summary>What a reload shows: every list of the board with its cards.</summary>
    private static async Task AssertBoardAsync(Browser member, Guid boardId, params string[] lists) =>
        Assert.Equal(
            lists,
            (await member.ReadBoardAsync(boardId)).Lists.Select(list =>
                $"{list.Name}: {string.Join(' ', list.Cards.Select(card => card.Title))}".TrimEnd()));
}
