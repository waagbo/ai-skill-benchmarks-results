using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using static TaskBoard.Api.Tests.TestCards;

namespace TaskBoard.Api.Tests;

public class ChecklistTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static ChecklistItemFields Item(string text, bool done = false) => new() { Text = text, Done = done };

    private static async Task<HttpResponseMessage> Save(HttpClient client, string url, params ChecklistItemFields[] items) =>
        await client.PutAsJsonAsync(url, await Open(client, url) with { Checklist = [.. items] });

    [Fact]
    public async Task Items_can_be_added_ticked_renamed_and_removed_by_saving_the_Card()
    {
        var client = await app.SignInAsync();
        var url = await NewCard(client, "Steps");
        Assert.Empty((await Open(client, url)).Checklist);

        await Save(client, url, Item("First"), Item("Second"), Item("Third"));
        Assert.Equal([Item("First"), Item("Second"), Item("Third")], (await Open(client, url)).Checklist);

        await Save(client, url, Item(" Second, renamed ", done: true), Item("Third"));
        Assert.Equal([Item("Second, renamed", done: true), Item("Third")], (await Open(client, url)).Checklist);

        await Save(client, url);
        Assert.Empty((await Open(client, url)).Checklist);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData(null)]
    [InlineData("too long")]
    public async Task An_item_that_breaks_a_rule_refuses_the_whole_Save(string? text)
    {
        var client = await app.SignInAsync();
        var url = await NewCard(client, "Rules");
        await Save(client, url, Item("Kept"));
        if (text == "too long")
            text = new string('x', ChecklistItemFields.MaxLength + 1);
        var opened = await Open(client, url);

        var response = await client.PutAsJsonAsync(url, opened with { Title = "Changed", Checklist = [Item("New"), Item(text!)] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equivalent(opened, await Open(client, url), strict: true);
    }

    [Fact]
    public async Task A_change_to_the_Checklist_makes_an_older_Save_be_refused()
    {
        var alice = await app.SignInAsync();
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var url = await NewCard(alice, "Both");
        await Save(alice, url, Item("Draw"));
        var opened = await Open(alice, url);
        await Save(bob, url, Item("Draw", done: true));

        var response = await alice.PutAsJsonAsync(url, opened with { Checklist = [] });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal([Item("Draw", done: true)], (await Open(alice, url)).Checklist);
    }

    [Fact]
    public async Task The_Board_shows_the_progress_of_a_Checklist_and_none_without_items()
    {
        var client = await app.SignInAsync();
        var url = await NewCard(client, "Progress");
        async Task<ChecklistProgress?> Shown() =>
            (await SeededBoard(client)).Lists[0].Cards.Single(c => c.Title == "Progress").Checklist;
        Assert.Null(await Shown());

        await Save(client, url, Item("One", done: true), Item("Two"));
        Assert.Equal(new ChecklistProgress(1, 2), await Shown());

        await Save(client, url);
        Assert.Null(await Shown());
    }

    [Fact]
    public async Task The_seeded_Cards_have_the_progress_of_the_task()
    {
        await using var fresh = new TaskBoardApp();
        var board = await SeededBoard(await fresh.SignInAsync());

        var progress = board.Lists.SelectMany(l => l.Cards)
            .Where(c => c.Checklist is not null)
            .ToDictionary(c => c.Title, c => c.Checklist!.ToString());

        Assert.Equivalent(new Dictionary<string, string>
        {
            ["Collect customer quotes"] = "0 of 4",
            ["Design the pricing page"] = "3 of 5",
            ["Move the blog to the new CMS"] = "6 of 9",
            ["Accessibility audit"] = "4 of 4",
            ["Set up the staging environment"] = "3 of 3",
        }, progress, strict: true);
    }
}
