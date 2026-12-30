using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class CardDetailTests(AppFixture app)
{
    [Fact]
    public async Task Checklist_items_keep_their_order_and_removed_ones_stay_in_the_database()
    {
        var (client, board, card) = await ArrangeAsync("Checklist");
        var list = board.Lists[0].Id;
        var save = card.Edit(list) with { Checklist = [new(null, "one", false), new(null, "two", false), new(null, "three", false)] };
        (await client.SaveAsync(board.Id, card, save)).EnsureSuccessStatusCode();
        card = await CardAsync(client, board.Id);
        var (one, two, three) = (card.Checklist[0], card.Checklist[1], card.Checklist[2]);

        save = card.Edit(list) with { Checklist = [new(null, "four", false), new(three.Id, "3", true), new(one.Id, "one", false)] };
        (await client.SaveAsync(board.Id, card, save)).EnsureSuccessStatusCode();

        var after = await CardAsync(client, board.Id);
        Assert.Equal(["one", "3", "four"], after.Checklist.Select(i => i.Text));
        Assert.Equal([false, true, false], after.Checklist.Select(i => i.Done));
        Assert.Equal(card.Version + 1, after.Version);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.NotNull((await db.Set<ChecklistItem>().SingleAsync(i => i.Id == two.Id)).RemovedAt);
    }

    [Fact]
    public async Task Labels_and_members_can_be_put_on_a_card()
    {
        var (client, board, card) = await ArrangeAsync("Putting on");
        var bug = await CreateLabelAsync(client, board.Id, "Bug", LabelColor.Pink);
        var idea = await CreateLabelAsync(client, board.Id, "Idea", LabelColor.Pink);
        var me = board.Members.Single().Id;

        var save = card.Edit(board.Lists[0].Id) with { LabelIds = [idea.Id, bug.Id], AssigneeIds = [me] };
        (await client.SaveAsync(board.Id, card, save)).EnsureSuccessStatusCode();

        var after = await CardAsync(client, board.Id);
        Assert.Equal([idea.Id, bug.Id], after.LabelIds);
        Assert.Equal([me], after.AssigneeIds);
    }

    [Fact]
    public async Task Only_members_and_labels_of_the_board_can_be_put_on_a_card()
    {
        var (client, board, card) = await ArrangeAsync("Outsiders");
        var seeded = await client.SeededBoardAsync();
        var outsider = seeded.Members.Single(m => m.Name == "Bob Lind").Id;
        var list = board.Lists[0].Id;

        var requests = new[]
        {
            card.Edit(list) with { AssigneeIds = [outsider] },
            card.Edit(list) with { LabelIds = [seeded.Labels[0].Id] },
            card.Edit(list) with { Checklist = [new(seeded.Lists.SelectMany(l => l.Cards).SelectMany(c => c.Checklist).First().Id, "x", true)] },
            card.Edit(list) with { Checklist = [new(null, " ", false)] },
        };

        foreach (var request in requests)
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SaveAsync(board.Id, card, request)).StatusCode);
    }

    [Fact]
    public async Task Label_names_are_unique_on_their_board_and_can_be_changed()
    {
        var (client, board, _) = await ArrangeAsync("Label names");
        var bug = await CreateLabelAsync(client, board.Id, " Bug ", LabelColor.Teal);
        await CreateLabelAsync(client, board.Id, "Idea", LabelColor.Blue);

        var duplicate = await client.PostAsJsonAsync($"/api/boards/{board.Id}/labels", new CreateLabelRequest("BUG", LabelColor.Amber));
        var clash = await client.PutAsJsonAsync($"/api/boards/{board.Id}/labels/{bug.Id}", new NameRequest("idea"));
        var badColour = await client.PostAsJsonAsync($"/api/boards/{board.Id}/labels", new CreateLabelRequest("Odd", (LabelColor)9));
        (await client.PutAsJsonAsync($"/api/boards/{board.Id}/labels/{bug.Id}", new NameRequest("Defect"))).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, clash.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badColour.StatusCode);
        var labels = (await client.BoardAsync(board.Id)).Labels;
        Assert.Equal([("Defect", LabelColor.Teal), ("Idea", LabelColor.Blue)], labels.Select(l => (l.Name, l.Color)));
    }

    private static async Task<LabelDto> CreateLabelAsync(HttpClient client, Guid boardId, string name, LabelColor colour)
    {
        var response = await client.PostAsJsonAsync($"/api/boards/{boardId}/labels", new CreateLabelRequest(name, colour));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LabelDto>())!;
    }

    private static async Task<CardDto> CardAsync(HttpClient client, Guid boardId) =>
        (await client.BoardAsync(boardId)).Lists[0].Cards[0];

    private async Task<(HttpClient, BoardDto, CardDto)> ArrangeAsync(string name)
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        var board = await client.CreateBoardAsync(name);
        var list = await client.AddListAsync(board.Id, "Todo");
        var card = await client.AddCardAsync(board.Id, list, "a");
        return (client, await client.BoardAsync(board.Id), card);
    }
}
