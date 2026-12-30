using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class CardTests(Postgres postgres)
{
    private const string Pricing = "Design the pricing page";

    private static SaveCardRequest Unchanged(CardDto card) => new(
        card.Version, card.ListId, card.Title, card.Description, card.DueDate, card.LabelIds, card.AssigneeIds, card.Checklist);

    private static string Url(Seeded s, CardDto card) => $"{s.Url}/cards/{card.Id}";

    private static async Task<HttpResponseMessage> Drag(Seeded s, CardSummaryDto card, string list, string? before = null) =>
        await s.Alice.Post($"{s.Url}/cards/{card.Id}/move", new MoveCardRequest(
            (await s.List(list)).Id, before is null ? null : (await s.Card(before)).Id, card.PlaceVersion));

    [Fact]
    public async Task Saving_a_card_stores_every_field()
    {
        await using var s = await Seeded.Start(postgres);
        var card = await s.Open(Pricing);
        var labels = new List<Guid> { await s.Label("Research"), await s.Label("Content") };
        var people = new List<Guid> { await s.Member("Bob Lind"), await s.Member("Alice Berg") };
        var items = new List<ChecklistItemDto>
        {
            card.Checklist[4] with { Text = " Review with support ", Done = true },
            card.Checklist[0],
            new(null, "Ship it", false),
        };

        await s.Alice.Put(Url(s, card), new SaveCardRequest(
            card.Version, card.ListId, "  Price page ", "One\n\nTwo", new DateOnly(2027, 3, 1), labels, people, items)).Read<object>();

        var saved = await s.Alice.Get(Url(s, card)).Read<CardDto>();
        Assert.Equal("Price page", saved.Title);
        Assert.Equal("One\n\nTwo", saved.Description);
        Assert.Equal(new DateOnly(2027, 3, 1), saved.DueDate);
        Assert.Equal(labels, saved.LabelIds);
        Assert.Equal(people, saved.AssigneeIds);
        // Items stay in the order they were added, whatever order they were sent in.
        Assert.Equal(["Compare three layouts", "Review with support", "Ship it"], saved.Checklist.Select(i => i.Text));
        Assert.Equal(card.Checklist[0].Id, saved.Checklist[0].Id);
        Assert.Equal(card.Checklist[4].Id, saved.Checklist[1].Id);
        Assert.True(saved.Version > card.Version);
    }

    [Fact]
    public async Task A_due_date_can_be_cleared()
    {
        await using var s = await Seeded.Start(postgres);
        var card = await s.Open(Pricing);

        await s.Alice.Put(Url(s, card), Unchanged(card) with { DueDate = null }).Read<object>();

        Assert.Null((await s.Card(Pricing)).DueDate);
    }

    [Fact]
    public async Task Text_over_the_limits_or_blank_is_refused_and_nothing_is_stored()
    {
        await using var s = await Seeded.Start(postgres);
        var card = await s.Open(Pricing);
        var ok = Unchanged(card) with { Title = "Changed" };
        SaveCardRequest[] bad =
        [
            ok with { Title = " " },
            ok with { Title = new string('x', 201) },
            ok with { Description = new string('x', 10_001) },
            ok with { Checklist = [new(null, " ", false)] },
            ok with { Checklist = [new(null, new string('x', 201), false)] },
        ];

        foreach (var request in bad)
        {
            await s.Alice.Put(Url(s, card), request).Refused(HttpStatusCode.BadRequest);
        }

        Assert.Equal(Pricing, (await s.Alice.Get(Url(s, card)).Read<CardDto>()).Title);
        await s.Alice.Put(Url(s, card), ok with { Description = new string('x', 10_000), Title = new string('y', 200) }).Read<object>();
    }

    // Titles of cards of 200 characters and descriptions of 10,000 are saved in the test above.
    [Fact]
    public async Task Names_and_items_of_the_longest_allowed_length_are_accepted()
    {
        await using var s = await Seeded.Start(postgres);
        var (name, title) = (new string('n', 100), new string('t', 200));
        var done = (await s.List("Done")).Id;

        await s.Alice.Post($"{s.Url}/lists", new NameRequest(name)).Read<object>();
        await s.Alice.Put($"{s.Url}/lists/{done}", new NameRequest(name)).Read<object>();
        await s.Alice.Post($"{s.Url}/lists/{done}/cards", new TitleRequest(title)).Read<object>();
        await s.Alice.Post($"{s.Url}/labels", new CreateLabelRequest(name, LabelColor.Teal)).Read<LabelDto>();
        var card = await s.Open(Pricing);
        await s.Alice.Put(Url(s, card), Unchanged(card) with { Checklist = [new(null, title, false)] }).Read<object>();

        Assert.Equal(title, Assert.Single((await s.Open(Pricing)).Checklist).Text);
    }

    [Fact]
    public async Task Lists_labels_assignees_and_items_of_elsewhere_are_refused()
    {
        await using var s = await Seeded.Start(postgres);
        var other = await s.Alice.Post("/api/boards", new NameRequest("Other")).Read<BoardSummaryDto>();
        await s.Alice.Post($"/api/boards/{other.Id}/lists", new NameRequest("Foreign")).Read<object>();
        var label = await s.Alice.Post($"/api/boards/{other.Id}/labels", new CreateLabelRequest("Foreign", LabelColor.Pink)).Read<LabelDto>();
        var foreignList = (await s.Alice.Get($"/api/boards/{other.Id}").Read<BoardDto>()).Lists[0].Id;
        var card = await s.Open(Pricing);
        var otherItem = (await s.Open("Accessibility audit")).Checklist[0];
        var carol = (await (await s.App.SignedIn("carol")).Get("/api/session").Read<UserDto>()).Id;

        await s.Alice.Put(Url(s, card), Unchanged(card) with { ListId = foreignList }).Refused(HttpStatusCode.BadRequest);
        await s.Alice.Put(Url(s, card), Unchanged(card) with { LabelIds = [label.Id] }).Refused(HttpStatusCode.BadRequest);
        await s.Alice.Put(Url(s, card), Unchanged(card) with { AssigneeIds = [carol] }).Refused(HttpStatusCode.BadRequest);
        await s.Alice.Put(Url(s, card), Unchanged(card) with { Checklist = [otherItem] }).Refused(HttpStatusCode.BadRequest);
        await s.Alice.Get($"/api/boards/{other.Id}/cards/{card.Id}").Refused(HttpStatusCode.NotFound);
        await s.Alice.Put($"/api/boards/{other.Id}/cards/{card.Id}", Unchanged(card) with { ListId = foreignList })
            .Refused(HttpStatusCode.NotFound);
        await s.Alice.Delete($"/api/boards/{other.Id}/cards/{card.Id}").Refused(HttpStatusCode.NotFound);
        await s.Alice.Post($"/api/boards/{other.Id}/cards/{card.Id}/move", new MoveCardRequest(foreignList, null, 0))
            .Refused(HttpStatusCode.NotFound);
        await s.Alice.Post($"/api/boards/{other.Id}/cards/{card.Id}/restore").Refused(HttpStatusCode.NotFound);

        Assert.Equal(card.Version, (await s.Alice.Get(Url(s, card)).Read<CardDto>()).Version);
    }

    [Fact]
    public async Task A_save_moves_the_card_to_the_bottom_of_the_chosen_list()
    {
        await using var s = await Seeded.Start(postgres);
        var card = await s.Open(Pricing);

        await s.Alice.Put(Url(s, card), Unchanged(card) with { ListId = (await s.List("Review")).Id }).Read<object>();

        Assert.Equal($"Accessibility audit, Contact form with spam filter, {Pricing}", await s.Titles("Review"));
    }

    [Fact]
    public async Task A_save_is_refused_when_someone_else_edited_the_card_since()
    {
        await using var s = await Seeded.Start(postgres);
        var mine = await s.Open(Pricing);
        await s.Alice.Put(Url(s, mine), Unchanged(mine) with { Title = "Theirs" }).Read<object>();

        await s.Alice.Put(Url(s, mine), Unchanged(mine) with { Title = "Mine" }).Refused(HttpStatusCode.Conflict);

        Assert.Equal("Theirs", (await s.Alice.Get(Url(s, mine)).Read<CardDto>()).Title);
    }

    [Fact]
    public async Task A_save_is_refused_when_the_card_changed_list_but_not_when_it_moved_within_one()
    {
        await using var s = await Seeded.Start(postgres);
        var mine = await s.Open(Pricing);

        (await Drag(s, await s.Card(Pricing), "In progress")).EnsureSuccessStatusCode();
        await s.Alice.Put(Url(s, mine), Unchanged(mine) with { Title = "Still mine" }).Read<object>();

        var again = await s.Alice.Get(Url(s, mine)).Read<CardDto>();
        (await Drag(s, await s.Card("Still mine"), "Done")).EnsureSuccessStatusCode();
        await s.Alice.Put(Url(s, again), Unchanged(again) with { Title = "Late" }).Refused(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Of_two_saves_sent_at_the_same_time_only_one_succeeds()
    {
        await using var s = await Seeded.Start(postgres);
        var card = await s.Open(Pricing);

        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(i =>
            s.Alice.Put(Url(s, card), Unchanged(card) with { Title = $"Save {i}" })));

        Assert.True(answers.Count(a => a.StatusCode == HttpStatusCode.NoContent) == 1, string.Join(", ", answers.Select(a => (int)a.StatusCode)));
        Assert.Equal(5, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task A_drag_places_a_card_within_a_list_and_between_lists()
    {
        await using var s = await Seeded.Start(postgres);

        (await Drag(s, await s.Card("Collect customer quotes"), "Backlog", before: "Write the redirect map")).EnsureSuccessStatusCode();
        Assert.Equal("Collect customer quotes, Write the redirect map, Choose an analytics tool", await s.Titles("Backlog"));

        (await Drag(s, await s.Card("Write the redirect map"), "Backlog")).EnsureSuccessStatusCode();
        Assert.Equal("Collect customer quotes, Choose an analytics tool, Write the redirect map", await s.Titles("Backlog"));

        (await Drag(s, await s.Card("Choose an analytics tool"), "Review", before: "Contact form with spam filter")).EnsureSuccessStatusCode();
        Assert.Equal("Accessibility audit, Choose an analytics tool, Contact form with spam filter", await s.Titles("Review"));
        Assert.Equal("Collect customer quotes, Write the redirect map", await s.Titles("Backlog"));
    }

    [Fact]
    public async Task A_drag_before_a_card_that_has_left_the_list_lands_at_the_bottom()
    {
        await using var s = await Seeded.Start(postgres);
        var gone = await s.Card("Accessibility audit");
        (await Drag(s, gone, "Done")).EnsureSuccessStatusCode();

        var card = await s.Card("Write the redirect map");
        var review = (await s.List("Review")).Id;
        await s.Alice.Post($"{s.Url}/cards/{card.Id}/move", new MoveCardRequest(review, gone.Id, card.PlaceVersion)).Read<object>();

        Assert.Equal("Contact form with spam filter, Write the redirect map", await s.Titles("Review"));
    }

    [Fact]
    public async Task A_drag_before_a_card_of_another_board_is_refused()
    {
        await using var s = await Seeded.Start(postgres);
        var other = await s.Alice.Post("/api/boards", new NameRequest("Other")).Read<BoardSummaryDto>();
        await s.Alice.Post($"/api/boards/{other.Id}/lists", new NameRequest("Foreign")).Read<object>();
        var list = (await s.Alice.Get($"/api/boards/{other.Id}").Read<BoardDto>()).Lists[0].Id;
        await s.Alice.Post($"/api/boards/{other.Id}/lists/{list}/cards", new TitleRequest("Theirs")).Read<object>();
        var foreign = (await s.Alice.Get($"/api/boards/{other.Id}").Read<BoardDto>()).Lists[0].Cards[0].Id;
        var card = await s.Card(Pricing);
        var review = (await s.List("Review")).Id;

        await s.Alice.Post($"{s.Url}/cards/{card.Id}/move", new MoveCardRequest(review, foreign, card.PlaceVersion))
            .Refused(HttpStatusCode.BadRequest);

        Assert.DoesNotContain(Pricing, await s.Titles("Review"));
    }

    [Theory]
    [InlineData("In progress")]
    [InlineData("Done")]
    public async Task A_drag_is_refused_when_someone_else_moved_the_card_since(string movedTo)
    {
        await using var s = await Seeded.Start(postgres);
        var seen = await s.Card(Pricing);
        (await Drag(s, seen, movedTo)).EnsureSuccessStatusCode();

        await (await Drag(s, seen, "Backlog")).AsTask().Refused(HttpStatusCode.Conflict);

        Assert.DoesNotContain(Pricing, await s.Titles("Backlog"));
    }

    [Fact]
    public async Task A_drag_still_works_after_someone_else_edited_the_card()
    {
        await using var s = await Seeded.Start(postgres);
        var seen = await s.Card(Pricing);
        var card = await s.Open(Pricing);
        await s.Alice.Put(Url(s, card), Unchanged(card) with { Description = "New" }).Read<object>();

        (await Drag(s, seen, "Done")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task A_drag_of_an_archived_card_or_into_a_removed_list_is_refused()
    {
        await using var s = await Seeded.Start(postgres);
        var seen = await s.Card(Pricing);
        await s.Alice.Post($"{s.Url}/lists", new NameRequest("Temp")).Read<object>();
        var temp = (await s.List("Temp")).Id;
        await s.Alice.Delete($"{s.Url}/lists/{temp}").Read<object>();

        await s.Alice.Post($"{s.Url}/cards/{seen.Id}/move", new MoveCardRequest(temp, null, seen.PlaceVersion))
            .Refused(HttpStatusCode.Conflict);

        var done = (await s.List("Done")).Id;
        await s.Alice.Delete($"{s.Url}/cards/{seen.Id}").Read<object>();
        await s.Alice.Post($"{s.Url}/cards/{seen.Id}/move", new MoveCardRequest(done, null, seen.PlaceVersion))
            .Refused(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_removed_card_is_archived_listed_newest_first_and_refuses_a_late_save()
    {
        await using var s = await Seeded.Start(postgres);
        var card = await s.Open(Pricing);
        await s.Alice.Delete(Url(s, card)).Read<object>();
        s.App.Clock.Advance(TimeSpan.FromMinutes(1));
        await s.Alice.Delete($"{s.Url}/cards/{(await s.Card("Write the redirect map")).Id}").Read<object>();

        var archive = await s.Alice.Get($"{s.Url}/archive").Read<List<ArchivedCardDto>>();

        Assert.Equal(["Write the redirect map|Backlog", $"{Pricing}|In progress"], archive.Select(a => $"{a.Title}|{a.ListName}"));
        Assert.Equal("This card was removed", await s.Alice.Put(Url(s, card), Unchanged(card)).Refused(HttpStatusCode.Conflict));
        Assert.Equal("This card was removed", await s.Alice.Get(Url(s, card)).Refused(HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Removing_a_card_works_after_someone_else_changed_it_and_keeps_the_change()
    {
        await using var s = await Seeded.Start(postgres);
        var card = await s.Open(Pricing);
        await s.Alice.Put(Url(s, card), Unchanged(card) with { Title = "Changed" }).Read<object>();

        await s.Alice.Delete(Url(s, card)).Read<object>();
        await s.Alice.Post($"{Url(s, card)}/restore").Read<object>();

        Assert.Equal("Changed", (await s.Alice.Get(Url(s, card)).Read<CardDto>()).Title);
    }

    [Fact]
    public async Task A_restored_card_returns_to_the_bottom_of_its_list_with_everything_it_had()
    {
        await using var s = await Seeded.Start(postgres);
        var card = await s.Open(Pricing);
        await s.Alice.Delete(Url(s, card)).Read<object>();

        await s.Alice.Post($"{Url(s, card)}/restore").Read<object>();

        Assert.Equal($"Move the blog to the new CMS, {Pricing}", await s.Titles("In progress"));
        var restored = await s.Alice.Get(Url(s, card)).Read<CardDto>();
        Assert.Equal(card.Description, restored.Description);
        Assert.Equal(card.Checklist, restored.Checklist);
        Assert.Equal(card.LabelIds, restored.LabelIds);
        Assert.Equal(card.AssigneeIds, restored.AssigneeIds);
        Assert.Equal(card.DueDate, restored.DueDate);
        Assert.Empty(await s.Alice.Get($"{s.Url}/archive").Read<List<ArchivedCardDto>>());
    }

    [Fact]
    public async Task A_card_whose_list_is_gone_is_restored_to_the_first_list_and_without_lists_it_says_so()
    {
        await using var s = await Seeded.Start(postgres);
        var card = await s.Open("Set up the staging environment");
        var done = (await s.List("Done")).Id;
        await s.Alice.Delete(Url(s, card)).Read<object>();
        await s.Alice.Delete($"{s.Url}/lists/{done}").Read<object>();

        await s.Alice.Post($"{Url(s, card)}/restore").Read<object>();
        Assert.EndsWith("Set up the staging environment", await s.Titles("Backlog"));

        foreach (var list in (await s.Board()).Lists)
        {
            foreach (var each in list.Cards)
            {
                await s.Alice.Delete($"{s.Url}/cards/{each.Id}").Read<object>();
            }

            await s.Alice.Delete($"{s.Url}/lists/{list.Id}").Read<object>();
        }

        Assert.Contains("Add a list", await s.Alice.Post($"{Url(s, card)}/restore").Refused(HttpStatusCode.Conflict));
    }
}

internal static class ResponseTasks
{
    public static Task<HttpResponseMessage> AsTask(this HttpResponseMessage response) => Task.FromResult(response);
}
