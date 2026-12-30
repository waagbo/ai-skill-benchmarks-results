using System.Net;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Cards;

// The tests share one board, so each changes only cards it added itself.
public class ChecklistTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Added_items_are_saved_in_order_and_counted_on_the_board()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Growing list");

        await SaveAsync(alice, board, opened, items => items.AddRange([New("  Book the room "), New("Send invites", ticked: true)]));
        var once = await alice.OpenAsync(board.Id, opened.Id);
        await SaveAsync(alice, board, once, items => items.Add(New("Order lunch")));

        var saved = await alice.OpenAsync(board.Id, opened.Id);
        Assert.Equal(["- Book the room", "x Send invites", "- Order lunch"], Lines(saved));
        Assert.NotEqual(opened.Version, once.Version);
        Assert.Equal((1, 3), await ProgressOnBoardAsync(alice, opened.Id));
    }

    [Fact]
    public async Task Items_can_be_ticked_unticked_and_renamed()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, card) = await AddCardWithItemsAsync(alice, "Changing list", New("Draft"), New("Check", ticked: true));

        await SaveAsync(alice, board, card, items =>
        {
            items[0].IsTicked = true;
            items[0].Text = "  Final draft ";
            items[1].IsTicked = false;
        });

        var saved = await alice.OpenAsync(board.Id, card.Id);
        Assert.Equal(["x Final draft", "- Check"], Lines(saved));
        Assert.Equal(card.Checklist.Select(item => item.Id), saved.Checklist.Select(item => item.Id));
        Assert.NotEqual(card.Version, saved.Version);
        Assert.Equal((1, 2), await ProgressOnBoardAsync(alice, card.Id));
    }

    [Fact]
    public async Task A_removed_item_is_no_longer_shown_or_counted()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, card) = await AddCardWithItemsAsync(
            alice, "Shrinking list", New("Keep"), New("Drop", ticked: true), New("Also keep"));

        await SaveAsync(alice, board, card, items => items.RemoveAt(1));

        var saved = await alice.OpenAsync(board.Id, card.Id);
        Assert.Equal(["- Keep", "- Also keep"], Lines(saved));
        Assert.NotEqual(card.Version, saved.Version);
        Assert.Equal((0, 2), await ProgressOnBoardAsync(alice, card.Id));

        // Items added afterwards still go to the bottom.
        await SaveAsync(alice, board, saved, items => items.Add(New("Last")));

        Assert.Equal(["- Keep", "- Also keep", "- Last"], Lines(await alice.OpenAsync(board.Id, card.Id)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Item_text_cannot_be_empty(string? text)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, card) = await AddCardWithItemsAsync(alice, "Strict list", New("Has text"));
        var adding = card.ToSaveRequest();
        adding.Checklist.Add(New(text!));
        var renaming = card.ToSaveRequest();
        renaming.Title = "Must not be stored";
        renaming.Checklist[0].Text = text!;

        using var added = await alice.SaveAsync(board.Id, card.Id, adding);
        using var renamed = await alice.SaveAsync(board.Id, card.Id, renaming);

        Assert.Equal(
            [HttpStatusCode.BadRequest, HttpStatusCode.BadRequest],
            new[] { added.StatusCode, renamed.StatusCode });
        var stored = await alice.OpenAsync(board.Id, card.Id);
        Assert.Equal((card.Title, card.Version), (stored.Title, stored.Version));
        Assert.Equal(["- Has text"], Lines(stored));
    }

    [Fact]
    public async Task A_save_naming_an_item_the_card_does_not_have_changes_nothing()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (_, other) = await AddCardWithItemsAsync(alice, "Other card", New("Not yours"));
        var (board, card) = await AddCardWithItemsAsync(alice, "Own card", New("Removed"), New("Own"));
        await SaveAsync(alice, board, card, items => items.RemoveAt(0));
        var current = await alice.OpenAsync(board.Id, card.Id);

        // Another card's item, a removed one, one that never existed, and the same one twice.
        foreach (var id in new[] { other.Checklist[0].Id, card.Checklist[0].Id, Guid.NewGuid(), current.Checklist[0].Id })
        {
            var request = current.ToSaveRequest();
            request.Checklist.Add(new ChecklistItemDraft { Id = id, Text = "Intruder" });

            using var response = await alice.SaveAsync(board.Id, card.Id, request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Equal(["- Own"], Lines(await alice.OpenAsync(board.Id, card.Id)));
        Assert.Equal(["- Not yours"], Lines(await alice.OpenAsync(board.Id, other.Id)));
    }

    [Fact]
    public async Task A_checklist_change_by_someone_else_makes_an_older_save_be_refused()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var (board, opened) = await AddCardWithItemsAsync(alice, "Shared list", New("Together"));
        var alices = opened.ToSaveRequest();
        alices.Title = "Alice was here";

        await SaveAsync(bob, board, opened, items => items[0].IsTicked = true);
        using var refused = await alice.SaveAsync(board.Id, opened.Id, alices);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        var stored = await alice.OpenAsync(board.Id, opened.Id);
        Assert.Equal("Shared list", stored.Title);
        Assert.Equal(["x Together"], Lines(stored));
    }

    [Fact]
    public async Task Saving_an_unchanged_checklist_keeps_the_version()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, card) = await AddCardWithItemsAsync(alice, "Settled list", New("Done", ticked: true), New("Open"));

        await SaveAsync(alice, board, card, _ => { });

        Assert.Equal(card.Version, (await alice.OpenAsync(board.Id, card.Id)).Version);
    }

    private static async Task<(BoardDetails Board, CardDetails Card)> AddCardWithItemsAsync(
        Browser member, string title, params ChecklistItemDraft[] items)
    {
        var (board, added) = await member.AddCardToSeededBoardAsync(title);
        await SaveAsync(member, board, added, checklist => checklist.AddRange(items));
        return (board, await member.OpenAsync(board.Id, added.Id));
    }

    private static ChecklistItemDraft New(string text, bool ticked = false) => new() { Text = text, IsTicked = ticked };

    private static IEnumerable<string> Lines(CardDetails card) =>
        card.Checklist.Select(item => $"{(item.IsTicked ? "x" : "-")} {item.Text}");

    /// <summary>Saves the card as it was opened, apart from what <paramref name="change"/> does to the checklist.</summary>
    private static async Task SaveAsync(
        Browser member, BoardDetails board, CardDetails opened, Action<List<ChecklistItemDraft>> change)
    {
        var request = opened.ToSaveRequest();
        change(request.Checklist);
        using var response = await member.SaveAsync(board.Id, opened.Id, request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<(int Done, int Total)> ProgressOnBoardAsync(Browser member, Guid cardId)
    {
        var card =
            (await member.ReadSeededBoardAsync()).Lists.SelectMany(list => list.Cards).Single(card => card.Id == cardId);
        return (card.ChecklistDone, card.ChecklistTotal);
    }
}
