using System.Net;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Cards;

// The tests share one board, so each changes only cards it added itself.
public class CardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_new_card_goes_to_the_bottom_of_its_list()
    {
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var board = await bob.ReadSeededBoardAsync();
        var backlog = List(board, "Backlog");

        using var response = await bob.PostAsync(
            ApiRoutes.CardsOfBoard(board.Id), new AddCardRequest(backlog.Id, "  Write the launch post  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(
            [.. backlog.Cards.Select(card => card.Title), "Write the launch post"],
            List(await bob.ReadSeededBoardAsync(), "Backlog").Cards.Select(card => card.Title));
    }

    [Fact]
    public async Task Opening_a_card_shows_all_its_fields()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();
        var list = List(board, "In progress");
        var summary = list.Cards.Single(card => card.Title == "Design the pricing page");

        var card = await alice.OpenAsync(board.Id, summary.Id);

        Assert.Equal((summary.Id, list.Id, "Design the pricing page"), (card.Id, card.ListId, card.Title));
        Assert.Equal(
            "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
            card.Description);
        Assert.Equal(summary.DueDate, card.DueDate);
        Assert.Equal(["Design"], card.LabelIds.Select(id => board.Labels.Single(label => label.Id == id).Name));
        Assert.Equal(["Alice Berg"], card.AssigneeIds.Select(id => board.Members.Single(m => m.UserId == id).DisplayName));
        Assert.Equal(
            [
                "x Compare three layouts",
                "x Agree on the plan names",
                "x Draw the desktop version",
                "- Draw the tablet version",
                "- Review with sales",
            ],
            card.Checklist.Select(item => $"{(item.IsTicked ? "x" : "-")} {item.Text}"));
    }

    [Fact]
    public async Task Saving_stores_every_field_at_once()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Draft title", "Backlog");
        var request = opened.ToSaveRequest();
        request.Title = "Final title";
        request.Description = "First line\nSecond line";
        request.DueDate = new DateOnly(2027, 3, 1);

        using var response = await alice.SaveAsync(board.Id, opened.Id, request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await alice.OpenAsync(board.Id, opened.Id);
        Assert.Equal(
            ("Final title", "First line\nSecond line", (DateOnly?)new DateOnly(2027, 3, 1)),
            (saved.Title, saved.Description, saved.DueDate));
        Assert.NotEqual(opened.Version, saved.Version);
    }

    [Fact]
    public async Task A_save_with_an_old_version_is_refused_and_overwrites_nothing()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Contested", "Backlog");
        var alices = opened.ToSaveRequest();
        alices.Title = "Alice was here";
        var bobs = opened.ToSaveRequest();
        bobs.Description = "Bob was here";

        using var first = await alice.SaveAsync(board.Id, opened.Id, alices);
        using var second = await bob.SaveAsync(board.Id, opened.Id, bobs);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var stored = await bob.OpenAsync(board.Id, opened.Id);
        Assert.Equal(("Alice was here", ""), (stored.Title, stored.Description));
    }

    [Fact]
    public async Task Of_simultaneous_saves_of_one_version_only_one_is_stored()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Raced", "Backlog");

        var responses = await Task.WhenAll(Enumerable.Range(1, 5).Select(number =>
        {
            var request = opened.ToSaveRequest();
            request.Title = $"Writer {number}";
            return alice.SaveAsync(board.Id, opened.Id, request);
        }));

        Assert.Equal(
            [HttpStatusCode.NoContent, .. Enumerable.Repeat(HttpStatusCode.Conflict, 4)],
            responses.Select(response => response.StatusCode).Order());
        Assert.Equal(opened.Version + 1, (await alice.OpenAsync(board.Id, opened.Id)).Version);
    }

    [Fact]
    public async Task Choosing_another_list_moves_the_card_to_the_bottom_of_it()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Moving on", "Backlog");
        var target = List(board, "Review");
        var request = opened.ToSaveRequest();
        request.ListId = target.Id;

        using var response = await alice.SaveAsync(board.Id, opened.Id, request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await alice.ReadSeededBoardAsync();
        Assert.Equal(
            [.. target.Cards.Select(card => card.Title), "Moving on"],
            List(after, "Review").Cards.Select(card => card.Title));
        Assert.DoesNotContain(opened.Id, List(after, "Backlog").Cards.Select(card => card.Id));
        Assert.NotEqual(opened.Version, (await alice.OpenAsync(board.Id, opened.Id)).Version);
    }

    [Fact]
    public async Task A_card_saved_in_its_own_list_keeps_its_position_and_its_neighbours_their_version()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (_, first) = await alice.AddCardToSeededBoardAsync("First of two", "Done");
        var (board, second) = await alice.AddCardToSeededBoardAsync("Second of two", "Done");
        var request = first.ToSaveRequest();
        request.Title = "Still first of two";

        using var response = await alice.SaveAsync(board.Id, first.Id, request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            [first.Id, second.Id],
            List(await alice.ReadSeededBoardAsync(), "Done").Cards.Select(card => card.Id).TakeLast(2));
        Assert.Equal(second.Version, (await alice.OpenAsync(board.Id, second.Id)).Version);
    }

    [Fact]
    public async Task Saving_without_changes_keeps_the_version()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Left alone", "Backlog");

        using var response = await alice.SaveAsync(board.Id, opened.Id, opened.ToSaveRequest());

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(opened.Version, (await alice.OpenAsync(board.Id, opened.Id)).Version);
    }

    [Fact]
    public async Task The_due_date_can_be_changed_and_cleared()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Dated", "Backlog");

        foreach (var dueDate in new DateOnly?[] { new(2027, 1, 5), new(2027, 2, 6), null })
        {
            var request = (await alice.OpenAsync(board.Id, opened.Id)).ToSaveRequest();
            request.DueDate = dueDate;
            using var response = await alice.SaveAsync(board.Id, opened.Id, request);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(dueDate, (await alice.OpenAsync(board.Id, opened.Id)).DueDate);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_new_card_needs_a_title(string? title)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();

        using var response = await alice.PostAsync(
            ApiRoutes.CardsOfBoard(board.Id), new AddCardRequest(List(board, "Review").Id, title!));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(
            List(await alice.ReadSeededBoardAsync(), "Review").Cards,
            card => string.IsNullOrWhiteSpace(card.Title));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_save_with_an_empty_title_is_refused_and_changes_nothing(string? title)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Keeps its title", "Backlog");
        var request = opened.ToSaveRequest();
        request.Title = title!;
        request.Description = "Must not be stored";
        request.ListId = List(board, "Done").Id;

        using var response = await alice.SaveAsync(board.Id, opened.Id, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var stored = await alice.OpenAsync(board.Id, opened.Id);
        Assert.Equal(
            ("Keeps its title", "", opened.ListId, opened.Version),
            (stored.Title, stored.Description, stored.ListId, stored.Version));
    }

    [Fact]
    public async Task A_save_naming_a_list_that_is_not_on_the_board_changes_nothing()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Stays put", "Backlog");
        var request = opened.ToSaveRequest();
        request.Title = "Must not be stored";
        request.ListId = Guid.NewGuid();

        using var response = await alice.SaveAsync(board.Id, opened.Id, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Stays put", (await alice.OpenAsync(board.Id, opened.Id)).Title);
    }

    [Fact]
    public async Task A_non_member_can_neither_add_open_nor_save_cards()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Private", "Backlog");
        var request = opened.ToSaveRequest();
        request.Title = "Carol was here";

        using var added = await carol.PostAsync(
            ApiRoutes.CardsOfBoard(board.Id), new AddCardRequest(opened.ListId, "Carol's card"));
        using var read = await carol.GetAsync(ApiRoutes.CardById(board.Id, opened.Id));
        using var saved = await carol.SaveAsync(board.Id, opened.Id, request);

        Assert.Equal(
            [HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound],
            new[] { added.StatusCode, read.StatusCode, saved.StatusCode });
        var titles = List(await alice.ReadSeededBoardAsync(), "Backlog").Cards.Select(card => card.Title).ToArray();
        Assert.Contains("Private", titles);
        Assert.DoesNotContain("Carol's card", titles);
        Assert.DoesNotContain("Carol was here", titles);
    }

    [Fact]
    public async Task No_card_can_be_added_or_moved_to_a_removed_list()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var (board, opened) = await alice.AddCardToSeededBoardAsync("Looking for a list", "Backlog");
        var listId = (await alice.AddListAsync(board.Id, "Short lived")).Id;
        using var removed = await alice.SendAsync(HttpMethod.Delete, ApiRoutes.ListById(board.Id, listId));
        var request = opened.ToSaveRequest();
        request.ListId = listId;

        using var added = await alice.PostAsync(ApiRoutes.CardsOfBoard(board.Id), new AddCardRequest(listId, "Lost"));
        using var saved = await alice.SaveAsync(board.Id, opened.Id, request);

        Assert.Equal(
            [HttpStatusCode.NoContent, HttpStatusCode.NotFound, HttpStatusCode.Conflict],
            new[] { removed.StatusCode, added.StatusCode, saved.StatusCode });
        Assert.Equal(opened.ListId, (await alice.OpenAsync(board.Id, opened.Id)).ListId);
    }

    [Fact]
    public async Task A_card_added_while_its_list_is_removed_is_never_lost()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var board = await alice.ReadSeededBoardAsync();

        for (var round = 0; round < 5; round++)
        {
            var listId = (await alice.AddListAsync(board.Id, $"Contested {round}")).Id;

            var adding = alice.PostAsync(ApiRoutes.CardsOfBoard(board.Id), new AddCardRequest(listId, "Racer"));
            var removing = alice.SendAsync(HttpMethod.Delete, ApiRoutes.ListById(board.Id, listId));
            using var added = await adding;
            using var removed = await removing;

            // Whichever came first, the other is refused.
            Assert.Contains(
                (added.StatusCode, removed.StatusCode),
                new[] { (HttpStatusCode.Created, HttpStatusCode.Conflict), (HttpStatusCode.NotFound, HttpStatusCode.NoContent) });
        }
    }

    private static ListDetails List(BoardDetails board, string name) => board.Lists.Single(list => list.Name == name);
}
