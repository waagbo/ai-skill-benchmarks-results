using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;

namespace TaskBoard.Api.Tests.Cards;

/// <summary>Each test has its own freshly seeded Board, so it can name the seeded Cards in their order.</summary>
public sealed class MoveCardTests : IAsyncLifetime
{
    private const int Backlog = 0, InProgress = 1, Done = 3;
    private const string Redirects = "Write the redirect map";
    private const string Analytics = "Choose an analytics tool";
    private const string Quotes = "Collect customer quotes";
    private const string Pricing = "Design the pricing page";
    private const string Blog = "Move the blog to the new CMS";

    private readonly AppFixture _app = new();
    private ApiSession _alice = null!;
    private BoardDetails _seeded = null!;

    public async Task InitializeAsync()
    {
        await _app.InitializeAsync();
        _alice = await _app.SignInAsync(Seed.Alice);
        _seeded = await _alice.SeededBoardAsync();
    }

    public Task DisposeAsync() => _app.DisposeAsync();

    [Theory]
    [InlineData(Seed.Alice)]
    [InlineData(Seed.Bob)]
    public async Task A_member_reorders_a_list_without_changing_any_version(string email)
    {
        var session = await _app.SignInAsync(email);

        var response = await MoveAsync(session, Card(Quotes), Backlog, before: Card(Redirects));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([Quotes, Redirects, Analytics], await TitlesAsync(Backlog));
        Assert.All((await ListAsync(Backlog)).Cards, c => Assert.Equal(1, c.Version));
    }

    [Fact]
    public async Task With_no_card_named_it_goes_to_the_end_of_its_list()
    {
        await MoveAsync(_alice, Card(Redirects), Backlog);

        Assert.Equal([Analytics, Quotes, Redirects], await TitlesAsync(Backlog));
    }

    [Theory]
    [InlineData(Blog, new[] { Pricing, Redirects, Blog })]
    [InlineData(null, new[] { Pricing, Blog, Redirects })]
    public async Task A_card_moves_to_a_place_in_another_list(string? before, string[] expected)
    {
        var response = await MoveAsync(_alice, Card(Redirects), InProgress, before is null ? null : Card(before));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(expected, await TitlesAsync(InProgress));
        Assert.Equal([Analytics, Quotes], await TitlesAsync(Backlog));
        // Only the Card that changed List changed version, not those that shifted around it.
        var cards = (await ListAsync(InProgress)).Cards.Concat((await ListAsync(Backlog)).Cards);
        Assert.All(cards, c => Assert.Equal(c.Title == Redirects ? 2 : 1, c.Version));
    }

    [Fact]
    public async Task The_new_position_survives_a_restart()
    {
        await MoveAsync(_alice, Card(Quotes), Done);

        await _app.RestartAsync();
        _alice = await _app.SignInAsync(Seed.Alice);

        Assert.Equal(["Set up the staging environment", Quotes], await TitlesAsync(Done));
    }

    [Theory]
    [InlineData(Backlog, HttpStatusCode.NoContent)]
    [InlineData(InProgress, HttpStatusCode.Conflict)]
    public async Task A_save_is_stale_after_a_move_to_another_list_but_not_after_a_move_within_one(int to, HttpStatusCode expected)
    {
        var bob = await _app.SignInAsync(Seed.Bob);
        var asAliceReadIt = _seeded.Lists[Backlog];
        var card = Card(Analytics);

        await MoveAsync(bob, card, to);
        var response = await _alice.SaveCardAsync(_seeded.Id, card.Id, asAliceReadIt.Unchanged(card) with { Title = "Renamed" });

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("list", HttpStatusCode.BadRequest)]
    [InlineData("before", HttpStatusCode.Conflict)]
    [InlineData("card", HttpStatusCode.NotFound)]
    public async Task A_move_naming_something_that_is_not_there_changes_nothing(string missing, HttpStatusCode expected)
    {
        var response = await _alice.MoveCardAsync(
            _seeded.Id,
            missing == "card" ? Guid.NewGuid() : Card(Redirects).Id,
            missing == "list" ? Guid.NewGuid() : _seeded.Lists[InProgress].Id,
            // A Card that is not, or is no longer, in the target List.
            missing == "before" ? Card(Quotes).Id : null);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal([Redirects, Analytics, Quotes], await TitlesAsync(Backlog));
        Assert.Equal([Pricing, Blog], await TitlesAsync(InProgress));
    }

    [Fact]
    public async Task Moves_made_at_once_all_succeed_and_lose_no_card()
    {
        var bob = await _app.SignInAsync(Seed.Bob);

        for (var round = 0; round < 5; round++)
        {
            var responses = await Task.WhenAll(
                MoveAsync(_alice, Card(Redirects), InProgress),
                MoveAsync(bob, Card(Analytics), InProgress, before: Card(Pricing)),
                MoveAsync(_alice, Card(Quotes), InProgress));
            Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));

            var titles = await TitlesAsync(InProgress);
            Assert.Equal([Analytics, Pricing, Blog], titles.Take(3));
            Assert.Equal([Quotes, Redirects], titles.Skip(3).Order());
            foreach (var title in new[] { Redirects, Analytics, Quotes })
            {
                await MoveAsync(_alice, Card(title), Backlog);
            }
        }
    }

    [Fact]
    public async Task A_non_member_cannot_move_a_card()
    {
        var carol = await _app.SignInAsync(Seed.Carol);
        var own = await carol.CreateBoardAsync("Carol's");

        var onOthersBoard = await MoveAsync(carol, Card(Redirects), Done);
        // Nor by naming another Board's Card and List under a Board she is on.
        var throughOwnBoard = await carol.MoveCardAsync(own.Id, Card(Redirects).Id, _seeded.Lists[Done].Id);

        Assert.Equal(HttpStatusCode.NotFound, onOthersBoard.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.Equal([Redirects, Analytics, Quotes], await TitlesAsync(Backlog));
    }

    /// <summary>A seeded Card as it was before the test moved anything.</summary>
    private CardDto Card(string title) => _seeded.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    private Task<HttpResponseMessage> MoveAsync(ApiSession session, CardDto card, int list, CardDto? before = null) =>
        session.MoveCardAsync(_seeded.Id, card.Id, _seeded.Lists[list].Id, before?.Id);

    private async Task<ListDto> ListAsync(int list) => (await _alice.BoardAsync(_seeded.Id)).Lists[list];

    private async Task<IEnumerable<string>> TitlesAsync(int list) => (await ListAsync(list)).Cards.Select(c => c.Title);
}
