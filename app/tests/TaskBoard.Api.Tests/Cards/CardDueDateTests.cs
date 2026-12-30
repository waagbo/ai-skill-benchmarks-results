using System.Net;
using TaskBoard.Api.Tests.Support;

namespace TaskBoard.Api.Tests.Cards;

public sealed class CardDueDateTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_member_sets_and_clears_the_due_date()
    {
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, card) = await bob.NewCardAsync();

        var set = await bob.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { DueDate = new DateOnly(2027, 3, 14) });

        Assert.Equal(HttpStatusCode.NoContent, set.StatusCode);
        var dated = (await bob.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal((new DateOnly(2027, 3, 14), card.Version + 1), (dated.DueDate, dated.Version));

        var cleared = await bob.SaveCardAsync(board.Id, card.Id, list.Unchanged(dated) with { DueDate = null });

        Assert.Equal(HttpStatusCode.NoContent, cleared.StatusCode);
        var undated = (await bob.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal((null, dated.Version + 1), (undated.DueDate, undated.Version));
    }

    [Fact]
    public async Task A_stale_save_leaves_the_due_date()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, asRead) = await alice.NewCardAsync();
        (await alice.SaveCardAsync(board.Id, asRead.Id, list.Unchanged(asRead) with { DueDate = new DateOnly(2027, 3, 14) }))
            .EnsureSuccessStatusCode();

        var response = await alice.SaveCardAsync(board.Id, asRead.Id,
            list.Unchanged(asRead) with { DueDate = new DateOnly(2028, 1, 1) });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(new DateOnly(2027, 3, 14), (await alice.FindCardAsync(board.Id, asRead.Id)).Card.DueDate);
    }
}
