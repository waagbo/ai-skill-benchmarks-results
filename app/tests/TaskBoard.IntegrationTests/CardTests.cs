using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public class CardTests(PostgresFixture postgres) : ApiTest(postgres)
{
    private Task<HttpResponseMessage> Save(Guid cardId, UpdateCardRequest request) =>
        Alice.PutAsJsonAsync($"{BoardUrl}/cards/{cardId}", request, Cancel);

    private Task<HttpResponseMessage> Move(string card, string list, string? before) => Bob.PutAsJsonAsync(
        $"{BoardUrl}/cards/{CardNamed(card).Id}/position",
        new MoveCardRequest(List(list).Id, before is null ? null : CardNamed(before).Id), Cancel);

    [Fact]
    public async Task A_new_card_goes_to_the_end_of_its_list()
    {
        await Expect(HttpStatusCode.NoContent, Bob.PostAsJsonAsync(
            $"{BoardUrl}/lists/{List("Done").Id}/cards", new CreateCardRequest(" Ship it "), Cancel));

        Assert.Equal(["Set up the staging environment", "Ship it"], Titles(await Reload(), "Done"));
    }

    [Fact]
    public async Task A_card_moves_within_its_list()
    {
        await Expect(HttpStatusCode.NoContent,
            Move("Collect customer quotes", "Backlog", before: "Write the redirect map"));

        Assert.Equal(["Collect customer quotes", "Write the redirect map", "Choose an analytics tool"],
            Titles(await Reload(), "Backlog"));
    }

    [Fact]
    public async Task A_card_moves_to_a_place_in_another_list_or_to_its_end()
    {
        await Expect(HttpStatusCode.NoContent,
            Move("Write the redirect map", "Review", before: "Contact form with spam filter"));
        await Expect(HttpStatusCode.NoContent, Move("Accessibility audit", "Done", before: null));

        var board = await Reload();
        Assert.Equal(["Choose an analytics tool", "Collect customer quotes"], Titles(board, "Backlog"));
        Assert.Equal(["Write the redirect map", "Contact form with spam filter"], Titles(board, "Review"));
        Assert.Equal(["Set up the staging environment", "Accessibility audit"], Titles(board, "Done"));
    }

    [Fact]
    public async Task A_move_next_to_a_card_that_has_left_the_list_is_a_conflict()
    {
        await Expect(HttpStatusCode.Conflict,
            Move("Write the redirect map", "Review", before: "Set up the staging environment"));

        Assert.Contains("Write the redirect map", Titles(await Reload(), "Backlog"));
    }

    [Fact]
    public async Task Changes_made_at_the_same_moment_keep_every_card_and_a_single_order()
    {
        var backlog = List("Backlog").Id;
        var creates = Enumerable.Range(0, 15).Select(i => Alice.PostAsJsonAsync(
            $"{BoardUrl}/lists/{backlog}/cards", new CreateCardRequest($"Card {i}"), Cancel));
        var moves = Seeded.Lists.SelectMany(l => l.Cards).Select(c => Bob.PutAsJsonAsync(
            $"{BoardUrl}/cards/{c.Id}/position", new MoveCardRequest(backlog, null), Cancel));

        foreach (var response in await Task.WhenAll(creates.Concat(moves)))
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        using var scope = App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Web.Data.AppDbContext>();
        var positions = db.Cards.Where(c => c.ListId == backlog).Select(c => c.Position).ToList();
        Assert.Equal(15 + 8, positions.Count);
        Assert.Equal(positions.Count, positions.Distinct().Count());
    }

    [Fact]
    public async Task Saving_the_dialog_stores_every_field()
    {
        var card = await Open("Design the pricing page");
        var content = Seeded.Labels.Single(l => l.Name == "Content").Id;
        var design = Seeded.Labels.Single(l => l.Name == "Design").Id;
        var bob = Seeded.Members.Single(m => m.Email == App.Bob).UserId;

        await Expect(HttpStatusCode.NoContent, Save(card.Id, new UpdateCardRequest(
            "Pricing", "New text", new DateOnly(2027, 2, 3), List("Review").Id,
            [content, design], [bob], [new("Second", false), new("First", true)], card.Version)));

        var saved = (await Alice.GetFromJsonAsync<CardDto>($"{BoardUrl}/cards/{card.Id}", Cancel))!;
        Assert.Equal("Pricing", saved.Title);
        Assert.Equal("New text", saved.Description);
        Assert.Equal(new DateOnly(2027, 2, 3), saved.DueDate);
        Assert.Equal(List("Review").Id, saved.ListId);
        Assert.Equal([content, design], saved.LabelIds);
        Assert.Equal([bob], saved.AssigneeIds);
        Assert.Equal([new("Second", false), new("First", true)], saved.Checklist);
        Assert.Equal(card.Version + 1, saved.Version);
        Assert.Equal("Pricing", Titles(await Reload(), "Review")[^1]);
    }

    [Fact]
    public async Task An_older_copy_cannot_overwrite_a_newer_one()
    {
        var card = await Open("Design the pricing page");
        await Expect(HttpStatusCode.NoContent, Save(card.Id, Unchanged(card) with { Title = "First" }));

        await Expect(HttpStatusCode.Conflict, Save(card.Id, Unchanged(card) with { Title = "Second" }));

        Assert.Contains("First", Titles(await Reload(), "In progress"));
    }

    [Fact]
    public async Task Saving_does_not_undo_a_move_made_while_the_dialog_was_open()
    {
        var card = await Open("Design the pricing page");
        await Expect(HttpStatusCode.NoContent, Move("Design the pricing page", "Done", before: null));

        await Expect(HttpStatusCode.NoContent, Save(card.Id, Unchanged(card) with { Description = "Edited" }));

        Assert.Contains("Design the pricing page", Titles(await Reload(), "Done"));
    }

    [Fact]
    public async Task A_card_that_breaks_a_limit_is_not_saved()
    {
        var card = await Open("Design the pricing page");
        var unchanged = Unchanged(card);

        await Expect(HttpStatusCode.BadRequest, Save(card.Id, unchanged with { Title = " " }));
        await Expect(HttpStatusCode.BadRequest,
            Save(card.Id, unchanged with { Description = new string('x', Limits.Description + 1) }));
        await Expect(HttpStatusCode.BadRequest, Save(card.Id, unchanged with { Checklist = [new(" ", false)] }));
        await Expect(HttpStatusCode.BadRequest, Save(card.Id, unchanged with { Checklist = [null!] }));
        await Expect(HttpStatusCode.BadRequest, Save(card.Id, unchanged with
        {
            Checklist = Enumerable.Repeat(new ChecklistItemDto("x", false), Limits.ChecklistItems + 1).ToList(),
        }));

        Assert.Equivalent(card, await Open("Design the pricing page"), strict: true);
    }

    [Fact]
    public async Task A_removed_card_is_gone()
    {
        var id = CardNamed("Design the pricing page").Id;

        await Expect(HttpStatusCode.NoContent, Bob.DeleteAsync($"{BoardUrl}/cards/{id}", Cancel));

        await Expect(HttpStatusCode.NotFound, Alice.GetAsync($"{BoardUrl}/cards/{id}", Cancel));
        await Expect(HttpStatusCode.NotFound, Bob.DeleteAsync($"{BoardUrl}/cards/{id}", Cancel));
        Assert.Equal(["Move the blog to the new CMS"], Titles(await Reload(), "In progress"));
    }

    [Fact]
    public async Task A_label_name_is_used_once_per_board()
    {
        await Expect(HttpStatusCode.OK, Bob.PostAsJsonAsync(
            $"{BoardUrl}/labels", new CreateLabelRequest("Urgent", LabelColor.Red), Cancel));
        await Expect(HttpStatusCode.Conflict, Bob.PostAsJsonAsync(
            $"{BoardUrl}/labels", new CreateLabelRequest("urgent", LabelColor.Green), Cancel));
        await Expect(HttpStatusCode.BadRequest, Bob.PostAsJsonAsync(
            $"{BoardUrl}/labels", new CreateLabelRequest("Odd", (LabelColor)99), Cancel));
    }
}
