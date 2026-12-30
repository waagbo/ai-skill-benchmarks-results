using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;

namespace TaskBoard.Api.Tests.Cards;

public sealed class AddCardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData(Seed.Alice)]
    [InlineData(Seed.Bob)]
    public async Task A_member_adds_a_card_at_the_bottom_of_a_list(string email)
    {
        var session = await app.SignInAsync(email);
        var board = await session.SeededBoardAsync();
        var title = $"Added by {email}";

        var response = await session.AddCardAsync(board.Id, board.Lists[0].Id, $"  {title}  ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var card = (await session.BoardAsync(board.Id)).Lists[0].Cards[^1];
        Assert.Equal((title, "", 1), (card.Title, card.Description, card.Version));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("too long")]
    public async Task A_card_needs_a_title_within_the_limit(string? title)
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.SeededBoardAsync();
        title = title == "too long" ? new string('x', Limits.CardTitle + 1) : title;

        var response = await alice.AddCardAsync(board.Id, board.Lists[3].Id, title);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single((await alice.SeededBoardAsync()).Lists[3].Cards);
    }

    [Fact]
    public async Task A_non_member_cannot_add_a_card()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var carol = await app.SignInAsync(Seed.Carol);
        var board = await alice.SeededBoardAsync();
        var own = await carol.CreateBoardAsync("Carol's");

        var onOthersBoard = await carol.AddCardAsync(board.Id, board.Lists[2].Id, "Sneaky");
        // Nor by naming another Board's List under a Board she is on.
        var throughOwnBoard = await carol.AddCardAsync(own.Id, board.Lists[2].Id, "Sneaky");

        Assert.Equal(HttpStatusCode.NotFound, onOthersBoard.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.Equal(2, (await alice.SeededBoardAsync()).Lists[2].Cards.Count);
    }
}
