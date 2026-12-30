using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

[Collection(ApiCollection.Name)]
public sealed class BoardApiTests(ApiFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Unauthenticated_requests_are_rejected()
    {
        var client = fixture.CreateAnonymousClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/boards")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Sneaky board"))).StatusCode);
    }

    [Fact]
    public async Task Wrong_password_is_rejected()
    {
        var client = fixture.CreateAnonymousClient();
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("alice@example.test", "not-the-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Development_seed_matches_the_contract()
    {
        var alice = await fixture.CreateClientAsync("alice@example.test");
        var boards = await alice.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Json);

        var summary = Assert.Single(boards!, b => b.Name == "Website relaunch");
        Assert.Equal(8, summary.CardCount);
        Assert.Equal(4, summary.ListCount);
        Assert.Equal(["Alice Berg", "Bob Lind"], summary.Members.Select(m => m.Name));

        var board = await GetBoardAsync(alice, summary.Id);
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal(5, board.Labels.Count);
        Assert.True(board.IsOwner);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var cards = board.Lists.SelectMany(l => l.Cards).ToList();

        var redirectMap = Assert.Single(cards, c => c.Title == "Write the redirect map");
        Assert.Equal("Backlog", board.Lists.Single(l => l.Id == redirectMap.ListId).Name);
        Assert.Equal(["Content"], redirectMap.Labels.Select(l => l.Name));

        var analytics = Assert.Single(cards, c => c.Title == "Choose an analytics tool");
        Assert.Equal(today.AddDays(14), analytics.DueDate);
        Assert.Equal(["Research"], analytics.Labels.Select(l => l.Name));
        Assert.Equal(["Bob Lind"], analytics.Assignees.Select(a => a.Name));
        Assert.Empty(analytics.Checklist);

        var quotes = Assert.Single(cards, c => c.Title == "Collect customer quotes");
        Assert.Equal(["Content", "Marketing"], quotes.Labels.Select(l => l.Name));
        Assert.Equal(4, quotes.Checklist.Count);
        Assert.All(quotes.Checklist, item => Assert.False(item.IsCompleted));

        var pricing = Assert.Single(cards, c => c.Title == "Design the pricing page");
        Assert.Equal("In progress", board.Lists.Single(l => l.Id == pricing.ListId).Name);
        Assert.Equal("Show the three plans side by side, with the yearly price first. The comparison table goes below the plans.", pricing.Description);
        Assert.Equal(today.AddDays(2), pricing.DueDate);
        Assert.Equal(5, pricing.Checklist.Count);
        Assert.Equal(3, pricing.Checklist.Count(i => i.IsCompleted));
        Assert.Equal(["Alice Berg"], pricing.Assignees.Select(a => a.Name));

        var blog = Assert.Single(cards, c => c.Title == "Move the blog to the new CMS");
        Assert.Equal(today.AddDays(-1), blog.DueDate);
        Assert.Equal(["Development", "Content"], blog.Labels.Select(l => l.Name));
        Assert.Equal(9, blog.Checklist.Count);
        Assert.Equal(6, blog.Checklist.Count(i => i.IsCompleted));
        Assert.Equal(["Alice Berg", "Bob Lind"], blog.Assignees.Select(a => a.Name));

        var audit = Assert.Single(cards, c => c.Title == "Accessibility audit");
        Assert.Equal(today.AddDays(1), audit.DueDate);
        Assert.Equal(4, audit.Checklist.Count);
        Assert.All(audit.Checklist, item => Assert.True(item.IsCompleted));

        var staging = Assert.Single(cards, c => c.Title == "Set up the staging environment");
        Assert.Equal(3, staging.Checklist.Count(i => i.IsCompleted));
        Assert.Equal(["Bob Lind"], staging.Assignees.Select(a => a.Name));
    }

    [Fact]
    public async Task Non_members_cannot_see_the_seeded_board()
    {
        var carol = await fixture.CreateClientAsync("carol@example.test");
        var alice = await fixture.CreateClientAsync("alice@example.test");
        var seeded = Assert.Single(
            (await alice.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Json))!,
            b => b.Name == "Website relaunch");

        var carolBoards = await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Json);
        Assert.DoesNotContain(carolBoards!, b => b.Id == seeded.Id);

        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/boards/{seeded.Id}")).StatusCode);

        var firstCard = (await GetBoardAsync(alice, seeded.Id)).Lists.SelectMany(l => l.Cards).First();
        Assert.Equal(HttpStatusCode.NotFound,
            (await carol.PatchAsJsonAsync($"/api/cards/{firstCard.Id}", new UpdateCardRequest(
                firstCard.Title, "hijacked", null, firstCard.ListId, [], [], []))).StatusCode);
    }

    [Fact]
    public async Task A_board_can_be_created_and_its_lists_and_cards_managed()
    {
        var alice = await fixture.CreateClientAsync("alice@example.test");
        var board = await CreateBoardAsync(alice, $"Lifecycle {Guid.NewGuid():N}");

        Assert.True(board.IsOwner);
        Assert.Equal(5, board.Labels.Count);
        Assert.Empty(board.Lists);

        var todo = await CreateListAsync(alice, board.Id, "Todo");
        var doing = await CreateListAsync(alice, board.Id, "Doing");

        var card = await CreateCardAsync(alice, todo.Id, "Ship the thing");
        Assert.Equal(todo.Id, card.ListId);

        await RenameListAsync(alice, todo.Id, "First");
        await MoveListAsync(alice, doing.Id, -1);

        board = await GetBoardAsync(alice, board.Id);
        Assert.Equal(["Doing", "First"], board.Lists.Select(l => l.Name));
        Assert.Equal(["First"], board.Lists.Where(l => l.Id == todo.Id).Select(l => l.Name));

        var design = board.Labels.First(l => l.Name == "Design");
        var aliceUser = board.Members.Single();
        var due = DateOnly.FromDateTime(DateTime.Today).AddDays(5);

        var update = new UpdateCardRequest(
            "Ship the thing, carefully",
            "A description written by the test.",
            due,
            doing.Id,
            [design.Id],
            [aliceUser.Id],
            [new ChecklistItemUpdate(null, "Write the tests", true),
             new ChecklistItemUpdate(null, "Deploy it", false)]);

        var updated = await UpdateCardAsync(alice, card.Id, update);
        Assert.Equal(doing.Id, updated.ListId);
        Assert.Equal("A description written by the test.", updated.Description);
        Assert.Equal(due, updated.DueDate);
        Assert.Equal(["Design"], updated.Labels.Select(l => l.Name));
        Assert.Equal([aliceUser.Id], updated.Assignees.Select(a => a.Id));
        Assert.Equal(2, updated.Checklist.Count);
        Assert.Equal(1, updated.Checklist.Count(i => i.IsCompleted));

        await MoveCardAsync(alice, card.Id, todo.Id, 0);
        board = await GetBoardAsync(alice, board.Id);
        Assert.Equal([card.Id], board.Lists.Single(l => l.Id == todo.Id).Cards.Select(c => c.Id));
        Assert.Empty(board.Lists.Single(l => l.Id == doing.Id).Cards);

        Assert.Equal(HttpStatusCode.NoContent, (await alice.DeleteAsync($"/api/cards/{card.Id}")).StatusCode);
        board = await GetBoardAsync(alice, board.Id);
        Assert.Empty(board.Lists.SelectMany(l => l.Cards));
    }

    [Fact]
    public async Task Card_positions_are_kept_when_cards_move()
    {
        var alice = await fixture.CreateClientAsync("alice@example.test");
        var board = await CreateBoardAsync(alice, $"Ordering {Guid.NewGuid():N}");
        var one = await CreateListAsync(alice, board.Id, "One");
        var two = await CreateListAsync(alice, board.Id, "Two");

        var a = await CreateCardAsync(alice, one.Id, "A");
        var b = await CreateCardAsync(alice, one.Id, "B");
        var c = await CreateCardAsync(alice, one.Id, "C");

        Assert.Equal(["A", "B", "C"], (await GetBoardAsync(alice, board.Id)).Lists.Single(l => l.Id == one.Id).Cards.Select(x => x.Title));

        await MoveCardAsync(alice, c.Id, one.Id, 0);
        Assert.Equal(["C", "A", "B"], (await GetBoardAsync(alice, board.Id)).Lists.Single(l => l.Id == one.Id).Cards.Select(x => x.Title));

        await MoveCardAsync(alice, a.Id, two.Id, 0);
        board = await GetBoardAsync(alice, board.Id);
        Assert.Equal(["C", "B"], board.Lists.Single(l => l.Id == one.Id).Cards.Select(x => x.Title));
        Assert.Equal(["A"], board.Lists.Single(l => l.Id == two.Id).Cards.Select(x => x.Title));

        await MoveCardAsync(alice, b.Id, two.Id, 100);
        board = await GetBoardAsync(alice, board.Id);
        Assert.Equal(["A", "B"], board.Lists.Single(l => l.Id == two.Id).Cards.Select(x => x.Title));
        Assert.Equal(["C"], board.Lists.Single(l => l.Id == one.Id).Cards.Select(x => x.Title));
    }

    [Fact]
    public async Task Only_the_owner_can_add_members_and_members_can_then_open_the_board()
    {
        var alice = await fixture.CreateClientAsync("alice@example.test");
        var bob = await fixture.CreateClientAsync("bob@example.test");
        var carol = await fixture.CreateClientAsync("carol@example.test");

        var board = await CreateBoardAsync(alice, $"Members {Guid.NewGuid():N}");

        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/boards/{board.Id}")).StatusCode);

        var bobAdded = await alice.PostAsJsonAsync($"/api/boards/{board.Id}/members",
            new AddMemberRequest("bob@example.test"));
        Assert.Equal(HttpStatusCode.Created, bobAdded.StatusCode);

        var bobCannotAdd = await bob.PostAsJsonAsync($"/api/boards/{board.Id}/members",
            new AddMemberRequest("carol@example.test"));
        Assert.Equal(HttpStatusCode.Forbidden, bobCannotAdd.StatusCode);

        var added = await alice.PostAsJsonAsync($"/api/boards/{board.Id}/members",
            new AddMemberRequest("carol@example.test"));
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);

        var carolBoards = await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Json);
        Assert.Contains(carolBoards!, b => b.Id == board.Id);
        Assert.Equal(HttpStatusCode.OK, (await carol.GetAsync($"/api/boards/{board.Id}")).StatusCode);

        var duplicate = await alice.PostAsJsonAsync($"/api/boards/{board.Id}/members",
            new AddMemberRequest("carol@example.test"));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    private static async Task<BoardDto> GetBoardAsync(HttpClient client, Guid boardId)
        => (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}", Json))!;

    private static async Task<BoardDto> CreateBoardAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name), Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardDto>(Json))!;
    }

    private static async Task<ListDto> CreateListAsync(HttpClient client, Guid boardId, string name)
    {
        var response = await client.PostAsJsonAsync($"/api/boards/{boardId}/lists", new CreateListRequest(name), Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ListDto>(Json))!;
    }

    private static async Task RenameListAsync(HttpClient client, Guid listId, string name)
    {
        var response = await client.PatchAsJsonAsync($"/api/lists/{listId}", new RenameListRequest(name), Json);
        response.EnsureSuccessStatusCode();
    }

    private static async Task MoveListAsync(HttpClient client, Guid listId, int offset)
    {
        var response = await client.PostAsJsonAsync($"/api/lists/{listId}/move", new MoveListRequest(offset), Json);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<CardDto> CreateCardAsync(HttpClient client, Guid listId, string title)
    {
        var response = await client.PostAsJsonAsync($"/api/lists/{listId}/cards", new CreateCardRequest(title), Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CardDto>(Json))!;
    }

    private static async Task<CardDto> UpdateCardAsync(HttpClient client, Guid cardId, UpdateCardRequest request)
    {
        var response = await client.PatchAsJsonAsync($"/api/cards/{cardId}", request, Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CardDto>(Json))!;
    }

    private static async Task MoveCardAsync(HttpClient client, Guid cardId, Guid toListId, int index)
    {
        var response = await client.PostAsJsonAsync($"/api/cards/{cardId}/move", new MoveCardRequest(toListId, index), Json);
        response.EnsureSuccessStatusCode();
    }
}
