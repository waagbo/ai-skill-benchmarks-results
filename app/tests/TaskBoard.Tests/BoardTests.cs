using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

public class BoardTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>A fresh board owned by Alice with one list and three cards, so tests do not disturb each other.</summary>
    private async Task<(HttpClient Alice, BoardDto Board, string Url)> NewBoard()
    {
        var alice = await app.SignedInAs("alice");
        var board = await alice.PostAsJsonAsync("api/boards", new NameRequest("Test"), Ct).Read<BoardDto>();
        var url = $"api/boards/{board.Id}";
        board = await alice.PostAsJsonAsync($"{url}/lists", new NameRequest("To do"), Ct).Read<BoardDto>();
        foreach (var title in new[] { "A", "B", "C" })
            board = await alice.PostAsJsonAsync($"{url}/lists/{board.Lists[0].Id}/cards", new NameRequest(title), Ct).Read<BoardDto>();
        return (alice, board, url);
    }

    private static SaveCardRequest Unchanged(CardDto c) =>
        new(c.Version, c.Title, c.Description, c.DueDate, null, c.LabelIds, c.AssigneeIds, c.Checklist);

    private static string Titles(ListDto list) => string.Concat(list.Cards.Select(c => c.Title));

    [Fact]
    public async Task Seed_data_matches_the_task()
    {
        var alice = await app.SignedInAs("alice");
        var summaries = await alice.GetAsync("api/boards", Ct).Read<List<BoardSummaryDto>>();
        var id = summaries.Single(b => b.Name == "Website relaunch").Id;
        var board = await alice.GetAsync($"api/boards/{id}", Ct).Read<BoardDto>();

        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal([3, 2, 2, 1], board.Lists.Select(l => l.Cards.Count));
        var blog = board.Lists[1].Cards[1];
        Assert.Equal(DateOnly.FromDateTime(DateTime.Now).AddDays(-1), blog.DueDate);
        Assert.Equal((6, 9), (blog.Checklist.Count(i => i.Done), blog.Checklist.Count));
        Assert.Equal(2, blog.AssigneeIds.Count);

        var carol = await app.SignedInAs("carol");
        Assert.Empty(await carol.GetAsync("api/boards", Ct).Read<List<BoardSummaryDto>>());
    }

    [Fact]
    public async Task Nothing_is_available_without_signing_in()
    {
        var (_, board, url) = await NewBoard();
        var anonymous = app.Anonymous();
        await anonymous.GetAsync("api/boards", Ct).Expect(HttpStatusCode.Unauthorized);
        await anonymous.GetAsync(url, Ct).Expect(HttpStatusCode.Unauthorized);
        await anonymous.GetAsync($"{url}/archived-cards", Ct).Expect(HttpStatusCode.Unauthorized);
        await anonymous.PostAsJsonAsync($"{url}/lists", new NameRequest("x"), Ct).Expect(HttpStatusCode.Unauthorized);
        await anonymous.PutAsJsonAsync($"{url}/cards/{board.Lists[0].Cards[0].Id}", Unchanged(board.Lists[0].Cards[0]), Ct)
            .Expect(HttpStatusCode.Unauthorized);
        await anonymous.PostAsJsonAsync("api/auth/login", new LoginRequest("alice@example.test", "wrong"), Ct)
            .Expect(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Changes_without_the_csrf_header_are_refused()
    {
        var alice = await app.SignedInAs("alice");
        alice.DefaultRequestHeaders.Remove(Csrf.Header);
        await alice.PostAsJsonAsync("api/boards", new NameRequest("x"), Ct).Expect(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Non_members_can_neither_see_nor_change_a_board()
    {
        var (_, board, url) = await NewBoard();
        var (list, card) = (board.Lists[0], board.Lists[0].Cards[0]);
        var carol = await app.SignedInAs("carol");

        await carol.GetAsync(url, Ct).Expect(HttpStatusCode.NotFound);
        await carol.GetAsync($"{url}/archived-cards", Ct).Expect(HttpStatusCode.NotFound);
        await carol.DeleteAsync(url, Ct).Expect(HttpStatusCode.NotFound);
        await carol.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test"), Ct).Expect(HttpStatusCode.NotFound);
        await carol.PostAsJsonAsync($"{url}/labels", new LabelRequest("x", LabelColour.Teal), Ct).Expect(HttpStatusCode.NotFound);
        await carol.PostAsJsonAsync($"{url}/lists", new NameRequest("x"), Ct).Expect(HttpStatusCode.NotFound);
        await carol.PutAsJsonAsync($"{url}/lists/{list.Id}", new NameRequest("x"), Ct).Expect(HttpStatusCode.NotFound);
        await carol.PostAsJsonAsync($"{url}/lists/{list.Id}/cards", new NameRequest("x"), Ct).Expect(HttpStatusCode.NotFound);
        await carol.PostAsJsonAsync($"{url}/cards/{card.Id}/move", new MoveCardRequest(list.Id, null), Ct).Expect(HttpStatusCode.NotFound);
        await carol.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(card), Ct).Expect(HttpStatusCode.NotFound);
        await carol.PostAsync($"{url}/cards/{card.Id}/archive", null, Ct).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Ids_from_another_board_cannot_be_used()
    {
        var (alice, mine, url) = await NewBoard();
        var (_, other, otherUrl) = await NewBoard();
        var (card, foreign) = (mine.Lists[0].Cards[0], other.Lists[0].Cards[0]);

        await alice.PostAsJsonAsync($"{url}/cards/{foreign.Id}/move", new MoveCardRequest(mine.Lists[0].Id, null), Ct).Expect(HttpStatusCode.NotFound);
        await alice.PostAsJsonAsync($"{url}/cards/{card.Id}/move", new MoveCardRequest(other.Lists[0].Id, null), Ct).Expect(HttpStatusCode.BadRequest);
        await alice.PostAsJsonAsync($"{url}/lists/{other.Lists[0].Id}/cards", new NameRequest("x"), Ct).Expect(HttpStatusCode.NotFound);
        await alice.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(card) with { LabelIds = [other.Labels[0].Id] }, Ct).Expect(HttpStatusCode.BadRequest);
        var bob = (await app.SignedInAs("bob"));
        var bobId = (await bob.GetAsync("api/auth/me", Ct).Read<UserDto>()).Id;
        await alice.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(card) with { AssigneeIds = [bobId] }, Ct).Expect(HttpStatusCode.BadRequest);
        Assert.Equal("ABC", Titles((await alice.GetAsync(otherUrl, Ct).Read<BoardDto>()).Lists[0]));
    }

    [Fact]
    public async Task Owner_manages_members_and_deletes_the_board_members_do_everything_else()
    {
        var (alice, board, url) = await NewBoard();
        board = await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("bob@example.test"), Ct).Read<BoardDto>();
        var bobId = board.Members.Single(m => !m.IsOwner).UserId;
        var card = board.Lists[0].Cards[0];
        board = await alice.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(card) with { AssigneeIds = [bobId] }, Ct).Read<BoardDto>();

        var bob = await app.SignedInAs("bob");
        await bob.PostAsJsonAsync($"{url}/lists", new NameRequest("Bob's"), Ct).Read<BoardDto>();
        await bob.PostAsJsonAsync($"{url}/labels", new LabelRequest("Bug", LabelColour.Pink), Ct).Read<BoardDto>();
        await bob.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test"), Ct).Expect(HttpStatusCode.Forbidden);
        await bob.DeleteAsync($"{url}/members/{bobId}", Ct).Expect(HttpStatusCode.Forbidden);
        await bob.DeleteAsync(url, Ct).Expect(HttpStatusCode.Forbidden);

        await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("nobody@example.test"), Ct).Expect(HttpStatusCode.BadRequest);
        await alice.DeleteAsync($"{url}/members/{board.Members.Single(m => m.IsOwner).UserId}", Ct).Expect(HttpStatusCode.BadRequest);
        board = await alice.DeleteAsync($"{url}/members/{bobId}", Ct).Read<BoardDto>();
        Assert.Empty(board.Lists[0].Cards[0].AssigneeIds);
        await bob.GetAsync(url, Ct).Expect(HttpStatusCode.NotFound);

        await alice.DeleteAsync(url, Ct).Expect(HttpStatusCode.NoContent);
        await alice.GetAsync(url, Ct).Expect(HttpStatusCode.NotFound);
        Assert.DoesNotContain(await alice.GetAsync("api/boards", Ct).Read<List<BoardSummaryDto>>(), b => b.Id == board.Id);
    }

    [Fact]
    public async Task Cards_move_to_the_requested_place()
    {
        var (alice, board, url) = await NewBoard();
        board = await alice.PostAsJsonAsync($"{url}/lists", new NameRequest("Done"), Ct).Read<BoardDto>();
        var (todo, done) = (board.Lists[0].Id, board.Lists[1].Id);
        var ids = board.Lists[0].Cards.ToDictionary(c => c.Title, c => c.Id);
        Task<BoardDto> Move(string card, Guid list, string? before) => alice.PostAsJsonAsync(
            $"{url}/cards/{ids[card]}/move", new MoveCardRequest(list, before is null ? null : ids[before]), Ct).Read<BoardDto>();

        Assert.Equal("CAB", Titles((await Move("C", todo, "A")).Lists[0]));
        Assert.Equal("ABC", Titles((await Move("C", todo, null)).Lists[0]));
        await Move("B", done, null);
        board = await Move("A", done, "B");
        Assert.Equal(("C", "AB"), (Titles(board.Lists[0]), Titles(board.Lists[1])));
        board = await alice.PostAsJsonAsync($"{url}/lists/{done}/move", new MoveListRequest(0), Ct).Read<BoardDto>();
        Assert.Equal(["Done", "To do"], board.Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task Concurrent_additions_get_distinct_positions()
    {
        var (alice, board, url) = await NewBoard();
        var list = board.Lists[0].Id;
        await Task.WhenAll(Enumerable.Range(0, 10).Select(i =>
            alice.PostAsJsonAsync($"{url}/lists/{list}/cards", new NameRequest($"{i}"), Ct).Read<BoardDto>()));
        var after = await alice.GetAsync(url, Ct).Read<BoardDto>();
        var first = after.Lists[0].Cards.Select(c => c.Id).ToList();
        Assert.Equal(13, first.Distinct().Count());
        Assert.Equal(first, (await alice.GetAsync(url, Ct).Read<BoardDto>()).Lists[0].Cards.Select(c => c.Id));
    }

    [Fact]
    public async Task Saving_a_card_stores_every_field_and_rejects_a_stale_edit()
    {
        var (alice, board, url) = await NewBoard();
        var card = board.Lists[0].Cards[1];
        var request = Unchanged(card) with
        {
            Title = "Renamed", Description = "Text", DueDate = new DateOnly(2030, 1, 2),
            LabelIds = [board.Labels[0].Id], AssigneeIds = [board.Members[0].UserId],
            Checklist = [new(null, "one", true), new(null, "two", false)]
        };
        board = await alice.PutAsJsonAsync($"{url}/cards/{card.Id}", request, Ct).Read<BoardDto>();
        var saved = board.Lists[0].Cards[1];
        Assert.Equal(("Renamed", "Text", new DateOnly(2030, 1, 2)), (saved.Title, saved.Description, saved.DueDate));
        Assert.Equal(["one", "two"], saved.Checklist.Select(i => i.Text));
        Assert.Single(saved.LabelIds);
        Assert.Single(saved.AssigneeIds);

        await alice.PutAsJsonAsync($"{url}/cards/{card.Id}", request, Ct).Expect(HttpStatusCode.Conflict);

        board = await alice.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(saved) with { Checklist = [saved.Checklist[1]] }, Ct).Read<BoardDto>();
        Assert.Equal(["two"], board.Lists[0].Cards[1].Checklist.Select(i => i.Text));
    }

    [Fact]
    public async Task Removed_cards_are_archived_and_can_be_restored()
    {
        var (alice, board, url) = await NewBoard();
        var card = board.Lists[0].Cards[0];
        board = await alice.PostAsync($"{url}/cards/{card.Id}/archive", null, Ct).Read<BoardDto>();
        Assert.Equal("BC", Titles(board.Lists[0]));
        var archived = Assert.Single(await alice.GetAsync($"{url}/archived-cards", Ct).Read<List<ArchivedCardDto>>());
        Assert.Equal(("A", "To do"), (archived.Title, archived.ListName));

        board = await alice.PostAsync($"{url}/cards/{card.Id}/restore", null, Ct).Read<BoardDto>();
        Assert.Equal("BCA", Titles(board.Lists[0]));
    }

    [Fact]
    public async Task Label_names_are_unique_on_a_board()
    {
        var (alice, board, url) = await NewBoard();
        await alice.PostAsJsonAsync($"{url}/labels", new LabelRequest("design", LabelColour.Teal), Ct).Expect(HttpStatusCode.BadRequest);
        var label = board.Labels[0];
        board = await alice.PutAsJsonAsync($"{url}/labels/{label.Id}", new LabelRequest("Words", label.Colour), Ct).Read<BoardDto>();
        Assert.Contains(board.Labels, l => l.Id == label.Id && l.Name == "Words");
    }
}
