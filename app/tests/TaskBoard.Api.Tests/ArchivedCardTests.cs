using System.Net;
using System.Net.Http.Json;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class ArchivedCardTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Member_archives_a_Card_and_it_leaves_the_Board()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, user);
        var list = await owner.AddListAsync(board.Id);
        await owner.AddCardAsync(board.Id, list.Id, "Stays");
        var card = await owner.AddCardAsync(board.Id, list.Id, "Goes");

        var response = await member.ArchiveCardAsync(board.Id, card);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Stays"], (await owner.GetCardsAsync(board.Id, list.Id)).Select(c => c.Title));
        var opened = await owner.GetAsync($"/api/boards/{board.Id}/cards/{card.Id}", cancel);
        Assert.Equal(HttpStatusCode.NotFound, opened.StatusCode); // It is restored before it can be opened.
    }

    [Fact]
    public async Task Archiving_a_Card_from_an_out_of_date_dialog_is_refused()
    {
        var (browser, board, list) = await NewListAsync();
        var seen = await browser.AddCardAsync(board, list, "Card");
        await browser.SaveCardAsync(board, seen.Id, SaveCardRequest.From(seen) with { Title = "Edited" });

        var response = await browser.ArchiveCardAsync(board, seen);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Edited", Assert.Single(await browser.GetCardsAsync(board, list)).Title);
        Assert.Empty(await browser.GetArchivedCardsAsync(board));
    }

    [Fact]
    public async Task Archived_cards_are_listed_newest_first_with_the_List_each_was_in()
    {
        var (browser, board, toDo) = await NewListAsync("To do");
        var done = (await browser.AddListAsync(board, "Done")).Id;
        var first = await browser.AddCardAsync(board, toDo, "First removed");
        var second = await browser.AddCardAsync(board, done, "Second removed");
        var third = await browser.AddCardAsync(board, toDo, "Third removed");
        await browser.AddCardAsync(board, toDo, "Live");

        await browser.ArchiveCardAsync(board, first);
        await browser.ArchiveCardAsync(board, second);
        await browser.ArchiveCardAsync(board, third);

        Assert.Equal(
            [
                new ArchivedCardDto(third.Id, "Third removed", toDo, "To do"),
                new ArchivedCardDto(second.Id, "Second removed", done, "Done"),
                new ArchivedCardDto(first.Id, "First removed", toDo, "To do"),
            ],
            await browser.GetArchivedCardsAsync(board));
    }

    [Fact]
    public async Task An_Archived_card_says_which_List_it_was_in_also_after_that_List_is_removed()
    {
        var (browser, board, toDo) = await NewListAsync("To do");
        var removed = (await browser.AddListAsync(board, "To do")).Id; // Names need not differ.
        var added = await browser.AddCardAsync(board, toDo, "Moved");
        await browser.PostAsJsonAsync(
            $"/api/boards/{board}/cards/{added.Id}/move",
            new MoveCardRequest { FromListId = toDo, ToListId = removed, AboveCardId = null },
            cancel);
        await browser.ArchiveCardAsync(board, await browser.GetCardAsync(board, added.Id));
        await browser.RemoveListAsync(board, removed);

        Assert.Equal(removed, Assert.Single(await browser.GetArchivedCardsAsync(board)).ListId);
    }

    [Fact]
    public async Task A_save_or_a_drag_of_a_Card_that_has_meanwhile_been_archived_is_refused()
    {
        var (browser, board, list) = await NewListAsync();
        var done = (await browser.AddListAsync(board, "Done")).Id;
        var seen = await browser.AddCardAsync(board, list, "Card");
        await browser.ArchiveCardAsync(board, seen);

        var save = await browser.SaveCardAsync(board, seen.Id, SaveCardRequest.From(seen) with { Title = "Edited" });
        var drag = await browser.PostAsJsonAsync(
            $"/api/boards/{board}/cards/{seen.Id}/move",
            new MoveCardRequest { FromListId = list, ToListId = done, AboveCardId = null },
            cancel);
        var again = await browser.ArchiveCardAsync(board, seen);

        Assert.Equal(HttpStatusCode.NotFound, save.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, drag.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Empty(await browser.GetCardsAsync(board, done));
        Assert.Equal("Card", Assert.Single(await browser.GetArchivedCardsAsync(board)).Title);
    }

    [Fact]
    public async Task A_restored_Card_goes_to_the_bottom_of_its_List_with_its_fields_as_they_were()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, user);
        var list = (await owner.AddListAsync(board)).Id;
        var added = await owner.AddCardAsync(board, list, "Restored");
        await owner.AddCardAsync(board, list, "Stays");
        await owner.SaveCardAsync(board, added.Id, SaveCardRequest.From(added) with
        {
            Description = "Why it matters",
            DueDate = new DateOnly(2030, 3, 4),
            Checklist = [new ChecklistItemDraft { Id = null, Text = "Step", Done = true }],
        });
        var card = await owner.GetCardAsync(board, added.Id);
        await owner.ArchiveCardAsync(board, card);

        var response = await member.RestoreCardAsync(board, card.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Stays", "Restored"], (await owner.GetCardsAsync(board, list)).Select(c => c.Title));
        var restored = await owner.GetCardAsync(board, card.Id);
        Assert.Equal(card with { Version = restored.Version }, restored);
        // A dialog opened before it was removed is out of date.
        Assert.True(restored.Version > card.Version);
        Assert.Empty(await owner.GetArchivedCardsAsync(board));
    }

    [Fact]
    public async Task Only_an_Archived_card_can_be_restored()
    {
        var (browser, board, list) = await NewListAsync();
        var card = await browser.AddCardAsync(board, list, "Top");
        await browser.AddCardAsync(board, list, "Bottom");

        var response = await browser.RestoreCardAsync(board, card.Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["Top", "Bottom"], (await browser.GetCardsAsync(board, list)).Select(c => c.Title));
    }

    [Fact]
    public async Task A_non_Member_cannot_see_archive_or_restore_Cards()
    {
        var (browser, board, list) = await NewListAsync();
        var (stranger, otherBoard, _) = await NewListAsync();
        var live = await browser.AddCardAsync(board, list, "Live");
        var archived = await browser.AddCardAsync(board, list, "Archived");
        await browser.ArchiveCardAsync(board, archived);

        var responses = new[]
        {
            await stranger.GetAsync($"/api/boards/{board}/archived-cards", cancel),
            await stranger.ArchiveCardAsync(board, live),
            await stranger.RestoreCardAsync(board, archived.Id),
            // Nor by naming them as if they were on a Board of their own.
            await stranger.ArchiveCardAsync(otherBoard, live),
            await stranger.RestoreCardAsync(otherBoard, archived.Id),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Empty(await stranger.GetArchivedCardsAsync(otherBoard));
        Assert.Equal("Live", Assert.Single(await browser.GetCardsAsync(board, list)).Title);
        Assert.Equal("Archived", Assert.Single(await browser.GetArchivedCardsAsync(board)).Title);
    }

    private async Task<(HttpClient Browser, Guid Board, Guid List)> NewListAsync(string name = "To do")
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        return (browser, board.Id, (await browser.AddListAsync(board.Id, name)).Id);
    }
}
