using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;

namespace TaskBoard.Api.Tests.Cards;

public sealed class SaveChecklistTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Added_items_are_saved_in_order()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.NewCardAsync();

        var response = await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with
        {
            Checklist = [new(null, "  Draft  ", false), new(null, "Review", true)],
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = (await alice.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal([("Draft", false), ("Review", true)], saved.Checklist.Select(i => (i.Text, i.IsDone)));
        Assert.Equal(card.Version + 1, saved.Version);
    }

    [Fact]
    public async Task Items_are_ticked_unticked_renamed_and_removed()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.NewCardWithChecklistAsync(("Keep", false), ("Untick", true), ("Remove", false));
        var (keep, untick) = (card.Checklist[0], card.Checklist[1]);

        var response = await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with
        {
            Checklist = [new(keep.Id, "Renamed", true), new(untick.Id, "Untick", false), new(null, "Added", false)],
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = (await alice.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal(
            [("Renamed", true), ("Untick", false), ("Added", false)],
            saved.Checklist.Select(i => (i.Text, i.IsDone)));
        // The items that stayed are the same items.
        Assert.Equal([keep.Id, untick.Id], saved.Checklist.Take(2).Select(i => i.Id));
        Assert.Equal(card.Version + 1, saved.Version);
    }

    [Fact]
    public async Task Saving_the_checklist_as_it_was_leaves_the_version()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.NewCardWithChecklistAsync(("One", true), ("Two", false));

        var response = await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = (await alice.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal(card.Version, after.Version);
        Assert.Equal(card.Checklist, after.Checklist);
    }

    [Fact]
    public async Task A_stale_save_leaves_the_checklist_as_the_other_member_saved_it()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, asAliceReadIt) = await alice.NewCardWithChecklistAsync(("Step", false));
        var step = asAliceReadIt.Checklist[0];
        // Bob only ticks an item; that alone makes what Alice read stale.
        (await bob.SaveCardAsync(board.Id, asAliceReadIt.Id,
            list.Unchanged(asAliceReadIt) with { Checklist = [new(step.Id, "Step", true)] })).EnsureSuccessStatusCode();

        var response = await alice.SaveCardAsync(board.Id, asAliceReadIt.Id,
            list.Unchanged(asAliceReadIt) with { Checklist = [] });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var after = (await alice.FindCardAsync(board.Id, asAliceReadIt.Id)).Card;
        Assert.Equal([step with { IsDone = true }], after.Checklist);
    }

    [Theory]
    [InlineData("blank text")]
    [InlineData("text too long")]
    [InlineData("another card's item")]
    [InlineData("the same item twice")]
    [InlineData("no checklist")]
    public async Task An_invalid_checklist_is_refused_and_changes_nothing(string fault)
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (_, _, other) = await alice.NewCardWithChecklistAsync(("Theirs", false));
        var (board, list, card) = await alice.NewCardWithChecklistAsync(("Mine", false));
        var mine = new SaveChecklistItem(card.Checklist[0].Id, "Changed", true);
        IReadOnlyList<SaveChecklistItem>? checklist = fault switch
        {
            "blank text" => [mine, new(null, "  ", false)],
            "text too long" => [mine, new(null, new string('x', Limits.ChecklistItemText + 1), false)],
            "another card's item" => [mine, new(other.Checklist[0].Id, "Taken", false)],
            "the same item twice" => [mine, mine],
            _ => null,
        };

        var response = await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { Checklist = checklist });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var after = (await alice.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal(card.Version, after.Version);
        Assert.Equal(card.Checklist, after.Checklist);
    }
}

file static class ChecklistRequests
{
    /// <summary>A new Card on the seeded Board with these Checklist Items, as the Board then shows it.</summary>
    public static async Task<(BoardDetails Board, ListDto List, CardDto Card)> NewCardWithChecklistAsync(
        this ApiSession session, params (string Text, bool IsDone)[] items)
    {
        var (board, list, card) = await session.NewCardAsync();
        var response = await session.SaveCardAsync(board.Id, card.Id,
            list.Unchanged(card) with { Checklist = [.. items.Select(i => new SaveChecklistItem(null, i.Text, i.IsDone))] });
        response.EnsureSuccessStatusCode();
        var (newList, saved) = await session.FindCardAsync(board.Id, card.Id);
        return (await session.BoardAsync(board.Id), newList, saved);
    }
}
