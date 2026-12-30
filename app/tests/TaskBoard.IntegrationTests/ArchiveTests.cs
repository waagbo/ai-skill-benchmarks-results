using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class ArchiveTests(AppFixture app)
{
    [Fact]
    public async Task A_removed_card_can_be_restored_to_the_bottom_with_all_its_fields()
    {
        var (client, board) = await ArrangeAsync("Restore", "a", "b", "c");
        var list = board.Lists[0].Id;
        var a = board.Lists[0].Cards[0];
        var save = a.Edit(list) with
        {
            Description = "kept",
            DueDate = new DateOnly(2027, 1, 2),
            AssigneeIds = [board.Members[0].Id],
            Checklist = [new(null, "item", true)],
        };
        (await client.SaveAsync(board.Id, a, save)).EnsureSuccessStatusCode();
        a = (await client.BoardAsync(board.Id)).Lists[0].Cards[0];

        (await client.ArchiveAsync(board.Id, a)).EnsureSuccessStatusCode();

        Assert.Equal(["b", "c"], (await client.BoardAsync(board.Id)).Lists[0].Cards.Select(c => c.Title));
        var archived = Assert.Single(await client.ArchivedAsync(board.Id));
        Assert.Equal(("a", "Todo", false), (archived.Card.Title, archived.ListName, archived.ListRemoved));

        (await client.RestoreAsync(board.Id, archived.Card, null)).EnsureSuccessStatusCode();

        var cards = (await client.BoardAsync(board.Id)).Lists[0].Cards;
        Assert.Equal(["b", "c", "a"], cards.Select(c => c.Title));
        var restored = cards[^1];
        Assert.Equal(("kept", new DateOnly(2027, 1, 2)), (restored.Description, restored.DueDate!.Value));
        Assert.Equal(a.AssigneeIds, restored.AssigneeIds);
        Assert.Equal(a.Checklist, restored.Checklist);
        Assert.Empty(await client.ArchivedAsync(board.Id));
    }

    [Fact]
    public async Task Archived_cards_are_listed_newest_first()
    {
        var (client, board) = await ArrangeAsync("Newest", "a", "b");

        (await client.ArchiveAsync(board.Id, board.Lists[0].Cards[1])).EnsureSuccessStatusCode();
        (await client.ArchiveAsync(board.Id, board.Lists[0].Cards[0])).EnsureSuccessStatusCode();

        Assert.Equal(["a", "b"], (await client.ArchivedAsync(board.Id)).Select(c => c.Card.Title));
    }

    [Fact]
    public async Task A_card_whose_list_was_removed_needs_another_list()
    {
        var (client, board) = await ArrangeAsync("List gone", "a");
        (await client.ArchiveAsync(board.Id, board.Lists[0].Cards[0])).EnsureSuccessStatusCode();
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Lists.Where(l => l.Id == board.Lists[0].Id)
                .ExecuteUpdateAsync(set => set.SetProperty(l => l.RemovedAt, DateTimeOffset.UtcNow));
        }

        var archived = Assert.Single(await client.ArchivedAsync(board.Id));
        var without = await client.RestoreAsync(board.Id, archived.Card, null);
        var with = await client.RestoreAsync(board.Id, archived.Card, board.Lists[1].Id);

        Assert.True(archived.ListRemoved);
        Assert.Equal(HttpStatusCode.BadRequest, without.StatusCode);
        with.EnsureSuccessStatusCode();
        Assert.Equal("a", (await client.BoardAsync(board.Id)).Lists.Single().Cards.Single().Title);
    }

    [Fact]
    public async Task Removing_restoring_and_saving_an_outdated_card_is_refused()
    {
        var (client, board) = await ArrangeAsync("Stale archive", "a");
        var card = board.Lists[0].Cards[0];
        var list = board.Lists[0].Id;
        (await client.SaveAsync(board.Id, card, card.Edit(list) with { Title = "newer" })).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, (await client.ArchiveAsync(board.Id, card)).StatusCode);

        card = (await client.BoardAsync(board.Id)).Lists[0].Cards[0];
        (await client.ArchiveAsync(board.Id, card)).EnsureSuccessStatusCode();
        var archived = (await client.ArchivedAsync(board.Id))[0].Card;

        Assert.Equal(HttpStatusCode.Conflict, (await client.SaveAsync(board.Id, card, card.Edit(list))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.MoveAsync(board.Id, archived, list, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.RestoreAsync(board.Id, card, null)).StatusCode);
    }

    [Fact]
    public async Task Outsiders_cannot_read_the_archive()
    {
        var (_, board) = await ArrangeAsync("Private archive");
        var bob = await app.SignInAsync(AppFixture.Bob);

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board.Id}/archive")).StatusCode);
    }

    private async Task<(HttpClient, BoardDto)> ArrangeAsync(string name, params string[] cards)
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        var board = await client.CreateBoardAsync(name);
        var todo = await client.AddListAsync(board.Id, "Todo");
        await client.AddListAsync(board.Id, "Done");
        foreach (var card in cards)
            await client.AddCardAsync(board.Id, todo, card);
        return (client, await client.BoardAsync(board.Id));
    }
}
