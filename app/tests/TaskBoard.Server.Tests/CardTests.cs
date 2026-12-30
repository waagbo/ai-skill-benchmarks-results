using System.Net;
using System.Net.Http.Json;
using TaskBoard.Data.Tests;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

/// <summary>Adding a card and saving the card dialog.</summary>
public class CardTests(PostgresFixture postgres) : ServerTest(postgres)
{
    private const string Pricing = "Design the pricing page";

    [Fact]
    public async Task A_new_card_goes_to_the_end_of_its_list()
    {
        var review = await ListAsync("Review");

        var response = await Bob.PostAsJsonAsync(
            Url($"lists/{review.Id}/cards"), new CreateCardRequest(" Load test "), Cancel);

        await AssertStatusAsync(HttpStatusCode.Created, response);
        Assert.Equal(["Accessibility audit", "Contact form with spam filter", "Load test"], await TitlesAsync("Review"));
    }

    [Fact]
    public async Task Saving_the_dialog_stores_every_field()
    {
        var board = await BoardAsync();
        var card = await CardAsync(Pricing);
        var research = board.Labels.Single(l => l.Name == "Research").Id;
        var done = board.Lists.Single(l => l.Name == "Done").Id;
        var bobId = await UserIdAsync("Bob Lind");
        var due = new DateOnly(2027, 2, 28);

        var saved = await ReadAsync<CardDetails>(await SaveAsync(Bob, card.Id, new SaveCardRequest(
            card.Version,
            " Pricing page ",
            "Two plans now.\nNo table.",
            done,
            due,
            [research, card.LabelIds[0]],
            [bobId],
            [
                new(null, " Ask finance ", false),
                new(card.Checklist[3].Id, "Draw the tablet layout", true),
                new(card.Checklist[0].Id, card.Checklist[0].Text, false),
            ])));

        Assert.True(saved.Version > card.Version);
        var stored = await CardAsync(card.Id);
        Assert.Equivalent(saved, stored, strict: true);
        Assert.Equal(("Pricing page", "Two plans now.\nNo table.", done, due), (stored.Title, stored.Description, stored.ListId, stored.DueDate));
        Assert.Equal([research, card.LabelIds[0]], stored.LabelIds);
        Assert.Equal([bobId], stored.AssigneeIds);
        Assert.Equal(
            [("Ask finance", false), ("Draw the tablet layout", true), ("Compare three layouts", false)],
            stored.Checklist.Select(i => (i.Text, i.IsDone)));
        Assert.Equal(["Set up the staging environment", "Pricing page"], await TitlesAsync("Done"));

        // The items that were left out are kept in the database.
        await using var db = PostgresFixture.Connect(ConnectionString);
        var rows = db.ChecklistItems.Where(i => i.CardId == card.Id).ToList();
        Assert.Equal(6, rows.Count);
        Assert.Equal(3, rows.Count(i => i.RemovedAt is not null));
    }

    [Fact]
    public async Task Everything_optional_can_be_cleared()
    {
        var card = await CardAsync(Pricing);

        await ReadAsync<CardDetails>(await SaveAsync(Alice, card.Id, Unchanged(card) with
        {
            Description = "",
            DueDate = null,
            LabelIds = [],
            AssigneeIds = [],
            Checklist = [],
        }));

        var summary = await SummaryAsync(Pricing);
        Assert.Equal(("", null, 0), (summary.Description, summary.DueDate, summary.ChecklistTotal));
        Assert.Empty(summary.LabelIds);
        Assert.Empty(summary.AssigneeIds);
    }

    [Fact]
    public async Task A_save_over_someone_elses_change_is_refused_and_changes_nothing()
    {
        var alices = await CardAsync(Pricing);
        var bobs = await GetAsync<CardDetails>(Bob, Url($"cards/{alices.Id}"));
        var ticked = Unchanged(bobs).Checklist.Select(i => i with { IsDone = true }).ToList();
        await ReadAsync<CardDetails>(await SaveAsync(Bob, bobs.Id, Unchanged(bobs) with { Checklist = ticked }));

        var response = await SaveAsync(Alice, alices.Id, Unchanged(alices) with { Title = "Mine" });

        await AssertStatusAsync(HttpStatusCode.Conflict, response);
        Assert.Contains("Someone else changed this card", await response.Content.ReadAsStringAsync(Cancel));
        var stored = await CardAsync(alices.Id);
        Assert.Equal(Pricing, stored.Title);
        Assert.All(stored.Checklist, i => Assert.True(i.IsDone));

        // After a reload the change can be made.
        await ReadAsync<CardDetails>(await SaveAsync(Alice, alices.Id, Unchanged(stored) with { Title = "Mine" }));
    }

    [Fact]
    public async Task Of_saves_at_the_same_time_one_wins_and_the_others_are_told()
    {
        var card = await CardAsync(Pricing);

        var responses = await Task.WhenAll(Enumerable.Range(1, 8).Select(n => SaveAsync(
            Alice, card.Id, Unchanged(card) with { Title = $"Title {n}", Checklist = [new(null, $"Item {n}", false)] })));

        var winner = await ReadAsync<CardDetails>(Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var stored = await CardAsync(card.Id);
        Assert.Equal(winner.Title, stored.Title);
        Assert.Equal(winner.Checklist, stored.Checklist);
    }

    [Fact]
    public async Task A_save_without_a_change_gets_in_nobodys_way()
    {
        var card = await CardAsync(Pricing);

        var saved = await ReadAsync<CardDetails>(await SaveAsync(Bob, card.Id, Unchanged(card)));

        Assert.Equal(card.Version, saved.Version);
    }

    [Fact]
    public async Task A_save_needs_the_version_that_was_edited()
    {
        var card = await CardAsync(Pricing);

        var response = await SaveAsync(Alice, card.Id, Unchanged(card) with { Version = null });

        await AssertStatusAsync(HttpStatusCode.BadRequest, response);
    }

    // PostgreSQL stores no NUL character, so it must not get as far as the database as an error of the server.
    [Fact]
    public async Task Text_with_a_nul_character_is_a_bad_request()
    {
        var card = await CardAsync(Pricing);

        HttpResponseMessage[] responses =
        [
            await App.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest("a\0@example.test", "x"), Cancel),
            await Alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("a\0b"), Cancel),
            await SaveAsync(Alice, card.Id, Unchanged(card) with { Description = "a\0b" }),
        ];

        foreach (var response in responses)
        {
            await AssertStatusAsync(HttpStatusCode.BadRequest, response);
        }

        Assert.Equivalent(card, await CardAsync(card.Id), strict: true);
    }

    [Fact]
    public async Task A_save_that_is_not_valid_changes_nothing()
    {
        var card = await CardAsync(Pricing);
        var ok = Unchanged(card) with { Title = "Changed" };
        var otherItem = (await CardAsync("Accessibility audit")).Checklist[0];
        var carolId = Guid.NewGuid();

        SaveCardRequest[] requests =
        [
            ok with { Title = "  " },
            ok with { Title = new string('x', FieldLimits.CardTitle + 1) },
            ok with { Description = new string('x', FieldLimits.CardDescription + 1) },
            ok with { Description = null! },
            ok with { ListId = Guid.NewGuid() },
            ok with { LabelIds = [Guid.NewGuid()] },
            ok with { AssigneeIds = [carolId] },
            ok with { LabelIds = null! },
            ok with { Checklist = [new(null, " ", false)] },
            ok with { Checklist = [new(null, new string('x', FieldLimits.ChecklistItemText + 1), false)] },
            ok with { Checklist = [new(otherItem.Id, "Taken from another card", false)] },
            ok with { Checklist = [ok.Checklist[0], ok.Checklist[0]] },
            ok with { Checklist = [null!] },
        ];

        foreach (var request in requests)
        {
            await AssertStatusAsync(HttpStatusCode.BadRequest, await SaveAsync(Alice, card.Id, request));
        }

        Assert.Equivalent(card, await CardAsync(card.Id), strict: true);
    }
}
