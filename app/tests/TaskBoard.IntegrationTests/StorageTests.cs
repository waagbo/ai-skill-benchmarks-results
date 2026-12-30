using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using Xunit;

namespace TaskBoard.IntegrationTests;

/// <summary>What only a real database can show: what is stored, and what happens when writes collide.</summary>
public sealed class StorageTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Fact]
    public async Task A_new_board_has_its_creator_as_owner_and_its_own_labels()
    {
        var (alice, seeded, _) = await ArrangeAsync();

        var response = await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("  Garden  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var board = (await response.Content.ReadFromJsonAsync<BoardDto>())!;
        Assert.Equal("Garden", board.Name);
        Assert.True(board.IsOwner);
        Assert.Empty(board.Lists);
        Assert.Equal(seeded.Labels.Select(l => l.Name), board.Labels.Select(l => l.Name));
        Assert.Empty(seeded.Labels.Select(l => l.Id).Intersect(board.Labels.Select(l => l.Id)));

        // Renaming on one board leaves the other alone.
        await ReadBoardAsync(await alice.PutAsJsonAsync($"/api/boards/{board.Id}/labels/{board.Labels[0].Id}", new RenameLabelRequest("Seeds")));
        Assert.Contains((await SeededBoardAsync(alice)).Labels, l => l.Name == "Content");
    }

    [Fact]
    public async Task Labels_can_be_added_and_renamed()
    {
        var (alice, board, url) = await ArrangeAsync();
        var content = board.Labels.Single(l => l.Name == "Content");

        await ReadBoardAsync(await alice.PostAsJsonAsync($"{url}/labels", new CreateLabelRequest("Urgent", LabelColor.Pink)));
        await ReadBoardAsync(await alice.PutAsJsonAsync($"{url}/labels/{content.Id}", new RenameLabelRequest("Writing")));
        var duplicate = await alice.PostAsJsonAsync($"{url}/labels", new CreateLabelRequest("urgent", LabelColor.Teal));

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        board = await GetBoardAsync(alice, board.Id);
        Assert.Equal(["Design", "Development", "Marketing", "Research", "Urgent", "Writing"], board.Labels.Select(l => l.Name));
        Assert.Equal(LabelColor.Purple, board.Labels.Single(l => l.Name == "Writing").Color);
        Assert.Contains(content.Id, Card(board, "Write the redirect map").LabelIds);
    }

    [Fact]
    public async Task Every_field_of_a_card_is_stored()
    {
        var (alice, board, url) = await ArrangeAsync();
        var card = Card(board, "Design the pricing page");
        var development = board.Labels.Single(l => l.Name == "Development").Id;
        var bob = board.Members.Single(m => m.Email == Bob).Id;
        var due = new DateOnly(2030, 5, 17);

        await ReadBoardAsync(await alice.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(board, card) with
        {
            Title = "Pricing",
            Description = "New text",
            DueDate = due,
            LabelIds = [development, card.LabelIds[0]],
            AssigneeIds = [bob],
            Checklist = [card.Checklist[4] with { Done = true, Text = "Ask sales" }, card.Checklist[0], new ChecklistItemDto(null, "Ship it", false)],
            MoveToListId = List(board, "Review").Id,
        }));

        board = await GetBoardAsync(alice, board.Id);
        var saved = Card(board, "Pricing");
        Assert.Equal("New text", saved.Description);
        Assert.Equal(due, saved.DueDate);
        Assert.Equal([development, card.LabelIds[0]], saved.LabelIds);
        Assert.Equal([bob], saved.AssigneeIds);
        Assert.Equal(["Ask sales", "Compare three layouts", "Ship it"], saved.Checklist.Select(i => i.Text));
        Assert.Equal(card.Checklist[4].Id, saved.Checklist[0].Id);
        Assert.Equal("Pricing", Titles(board, "Review")[^1]);
    }

    [Fact]
    public async Task A_removed_card_is_archived_with_everything_on_it_and_can_be_restored()
    {
        var (alice, board, url) = await ArrangeAsync();
        var card = Card(board, "Design the pricing page");

        board = await ReadBoardAsync(await alice.PostAsJsonAsync($"{url}/cards/{card.Id}/archive", Seen(card)));

        Assert.Equal(["Move the blog to the new CMS"], Titles(board, "In progress"));
        var archived = Assert.Single((await alice.GetFromJsonAsync<List<ArchivedCardDto>>($"{url}/archived-cards"))!);
        Assert.Equal((card.Id, card.Title, "In progress"), (archived.Id, archived.Title, archived.ListName));

        board = await ReadBoardAsync(await alice.PostAsync($"{url}/cards/{card.Id}/restore", null));

        Assert.Equal(["Move the blog to the new CMS", card.Title], Titles(board, "In progress"));
        var restored = Card(board, card.Title);
        Assert.Equal(card.Checklist, restored.Checklist);
        Assert.Equal(card.AssigneeIds, restored.AssigneeIds);
        Assert.Equal(card.LabelIds, restored.LabelIds);
        Assert.Empty((await alice.GetFromJsonAsync<List<ArchivedCardDto>>($"{url}/archived-cards"))!);
    }

    [Fact]
    public async Task An_edit_by_someone_else_is_not_overwritten_or_archived_unseen()
    {
        var (alice, board, url) = await ArrangeAsync();
        var card = Card(board, "Write the redirect map");
        var address = $"{url}/cards/{card.Id}";
        await ReadBoardAsync(await alice.PutAsJsonAsync(address, Unchanged(board, card) with { Title = "Theirs" }));

        HttpResponseMessage[] stale =
        [
            await alice.PutAsJsonAsync(address, Unchanged(board, card) with { Title = "Mine" }),
            await alice.PostAsJsonAsync($"{address}/archive", Seen(card)),
        ];

        Assert.All(stale, response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        Assert.Contains("Theirs", Titles(await GetBoardAsync(alice, board.Id), "Backlog"));
    }

    [Theory]
    [InlineData("Done", null)]
    [InlineData("Backlog", "Write the redirect map")]
    public async Task A_move_by_someone_else_is_not_overwritten_or_archived_unseen(string toList, string? inFrontOf)
    {
        var (alice, board, url) = await ArrangeAsync();
        var card = Card(board, "Collect customer quotes");
        var address = $"{url}/cards/{card.Id}";
        var theirs = Move(card, List(board, toList).Id, inFrontOf is null ? null : Card(board, inFrontOf).Id);
        var after = await ReadBoardAsync(await alice.PostAsJsonAsync($"{address}/move", theirs));
        var review = List(board, "Review").Id;

        HttpResponseMessage[] stale =
        [
            await alice.PostAsJsonAsync($"{address}/move", Move(card, review)),
            await alice.PutAsJsonAsync(address, Unchanged(board, card) with { MoveToListId = review }),
            await alice.PostAsJsonAsync($"{address}/archive", Seen(card)),
        ];

        Assert.All(stale, response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        Assert.Equal(Titles(after, toList), Titles(await GetBoardAsync(alice, board.Id), toList));

        // The content did not change, so editing it is still fine, and leaves the card where they put it.
        var saved = await ReadBoardAsync(await alice.PutAsJsonAsync(address, Unchanged(board, card) with { Description = "Mine" }));
        Assert.Contains(card.Title, Titles(saved, toList));
    }

    [Fact]
    public async Task Of_simultaneous_edits_of_one_card_exactly_one_is_saved()
    {
        var (alice, board, url) = await ArrangeAsync();
        var card = Card(board, "Design the pricing page");

        var responses = await Task.WhenAll(Enumerable.Range(1, 8).Select(i =>
            alice.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(board, card) with { Title = $"Edit {i}" })));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var version = await InDatabaseAsync(async db => (await db.Cards.SingleAsync(c => c.Id == card.Id)).Version);
        Assert.Equal(card.Version + 1, version);
    }

    [Fact]
    public async Task Simultaneous_moves_leave_every_card_in_exactly_one_place()
    {
        var (alice, board, url) = await ArrangeAsync();
        var cards = board.Lists.SelectMany(l => l.Cards).ToList();
        var done = List(board, "Done").Id;

        var responses = await Task.WhenAll(cards.Select(c =>
            alice.PostAsJsonAsync($"{url}/cards/{c.Id}/move", Move(c, done))));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        board = await GetBoardAsync(alice, board.Id);
        Assert.Equal(cards.Select(c => c.Id).Order(), List(board, "Done").Cards.Select(c => c.Id).Order());

        var positions = await InDatabaseAsync(db => db.Cards.Where(c => c.ListId == done).Select(c => c.Position).Order().ToListAsync());
        Assert.Equal(Enumerable.Range(0, cards.Count), positions);
    }

    [Theory]
    [InlineData("""{ "title": "   " }""")]
    [InlineData("""{ "title": null }""")]
    [InlineData("{}")]
    [InlineData("not json")]
    public async Task Bad_input_is_a_bad_request(string body)
    {
        var (alice, board, url) = await ArrangeAsync();

        var response = await alice.PostAsync(
            $"{url}/lists/{board.Lists[0].Id}/cards",
            new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>A database made by the first version, with data in it, must open in this one.</summary>
    [Fact]
    public async Task An_existing_database_is_upgraded_without_losing_data()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(App.ConnectionString).Options;
        var (board, list, card) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        await using (var old = new AppDbContext(options))
        {
            await old.GetService<IMigrator>().MigrateAsync("Initial");
            await old.Database.ExecuteSqlAsync($"""
                INSERT INTO "Boards" ("Id", "Name", "CreatedAt") VALUES ({board}, 'Old board', now());
                INSERT INTO "Lists" ("Id", "BoardId", "Name", "Position") VALUES ({list}, {board}, 'Old list', 0);
                INSERT INTO "Cards" ("Id", "ListId", "Title", "Description", "Position", "Version")
                VALUES ({card}, {list}, 'Old card', '', 0, 0);
                """);
        }

        // Starting the application brings the database up to date.
        var (upgraded, deletedAt) = await InDatabaseAsync(async db => (
            await db.Cards.SingleAsync(c => c.Id == card),
            (await db.Boards.SingleAsync(b => b.Id == board)).DeletedAt));

        Assert.Equal(("Old card", null, 0), (upgraded.Title, upgraded.ArchivedAt, upgraded.MoveCount));
        Assert.Null(deletedAt);
    }
}
