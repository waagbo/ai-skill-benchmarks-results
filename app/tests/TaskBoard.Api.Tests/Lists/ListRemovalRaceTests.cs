using System.Net;
using System.Net.Http.Json;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Lists;

namespace TaskBoard.Api.Tests.Lists;

/// <summary>A List being removed while a Card is on its way into it: only one of the two may go through.</summary>
public sealed class ListRemovalRaceTests(AppFixture app) : IClassFixture<AppFixture>
{
    private const int Attempts = 40;

    public enum Way
    {
        Add,
        Drag,
        Save,
        Restore,
    }

    [Theory]
    [InlineData(Way.Add)]
    [InlineData(Way.Drag)]
    [InlineData(Way.Save)]
    [InlineData(Way.Restore)]
    public async Task A_card_never_ends_up_in_a_removed_list(Way way)
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.CreateBoardAsync($"Board {Guid.NewGuid():N}");
        var source = await AddListAsync(alice, board.Id, "Source");

        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var target = await AddListAsync(alice, board.Id, $"Target {attempt}");
            var arrive = await PrepareAsync(alice, board.Id, source, target, way);

            var arriving = arrive();
            var removing = alice.DeleteAsync($"/api/boards/{board.Id}/lists/{target}");
            var responses = await Task.WhenAll(arriving, removing);
            var (arrived, removed) = (responses[0], responses[1]);

            Assert.False(
                arrived.IsSuccessStatusCode && removed.IsSuccessStatusCode,
                $"Attempt {attempt}: the card went into the list ({arrived.StatusCode}) and the list was removed.");
            Assert.True((int)arrived.StatusCode < 500, $"{arrived.StatusCode}");
            Assert.True((int)removed.StatusCode < 500, $"{removed.StatusCode}");
        }
    }

    private static async Task<Func<Task<HttpResponseMessage>>> PrepareAsync(
        ApiSession session, Guid boardId, Guid source, Guid target, Way way)
    {
        if (way == Way.Add)
        {
            return () => session.AddCardAsync(boardId, target, "Arriving");
        }

        (await session.AddCardAsync(boardId, source, "Arriving")).EnsureSuccessStatusCode();
        var list = (await session.BoardAsync(boardId)).Lists.Single(l => l.Id == source);
        var card = list.Cards[^1];
        switch (way)
        {
            case Way.Drag:
                return () => session.MoveCardAsync(boardId, card.Id, target);
            case Way.Save:
                return () => session.SaveCardAsync(boardId, card.Id, list.Unchanged(card) with { ListId = target });
            default:
                // Restoring goes back to the Card's own List, so it has to have been archived there.
                (await session.MoveCardAsync(boardId, card.Id, target)).EnsureSuccessStatusCode();
                (await session.ArchiveCardAsync(boardId, card.Id)).EnsureSuccessStatusCode();
                return () => session.PostAsync($"/api/boards/{boardId}/cards/{card.Id}/restore", new RestoreCardRequest(null));
        }
    }

    private static async Task<Guid> AddListAsync(ApiSession session, Guid boardId, string name)
    {
        var response = await session.PostAsync($"/api/boards/{boardId}/lists", new ListNameRequest(name));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ListDto>())!.Id;
    }
}
