using System.Net;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Boards;

public class OpenBoardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData(SeedUsers.Alice)]
    [InlineData(SeedUsers.Bob)]
    public async Task A_member_reads_the_board_with_its_members(string email)
    {
        using var member = await app.SignedInAsync(email);

        var board = await member.ReadSeededBoardAsync();

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(m => m.DisplayName));
        Assert.Equal("Alice Berg", board.Members.Single(m => m.UserId == board.OwnerId).DisplayName);
    }

    [Fact]
    public async Task A_non_member_cannot_tell_the_board_from_one_that_does_not_exist()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = (await alice.ReadSeededBoardAsync()).Id;
        using var carol = await app.SignedInAsync(SeedUsers.Carol);

        using var theirs = await carol.GetAsync(ApiRoutes.BoardById(boardId));
        using var missing = await carol.GetAsync(ApiRoutes.BoardById(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, theirs.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(await BodyAsync(missing), await BodyAsync(theirs));
    }

    [Fact]
    public async Task The_lists_and_their_cards_come_in_order()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);

        var board = await alice.ReadSeededBoardAsync();

        Assert.Equal(
            [
                "Backlog: Write the redirect map, Choose an analytics tool, Collect customer quotes",
                "In progress: Design the pricing page, Move the blog to the new CMS",
                "Review: Accessibility audit, Contact form with spam filter",
                "Done: Set up the staging environment",
            ],
            board.Lists.Select(list => $"{list.Name}: {string.Join(", ", list.Cards.Select(card => card.Title))}"));
    }

    [Fact]
    public async Task The_cards_carry_their_labels_progress_and_assignees()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);

        var board = await alice.ReadSeededBoardAsync();

        Assert.Equal(
            ["Content Purple", "Design Orange", "Development Blue", "Marketing Pink", "Research Teal"],
            board.Labels.Select(label => $"{label.Name} {label.Color}"));
        // Title | labels in the order added | checklist done/total | assignees
        Assert.Equal(
            [
                "Write the redirect map | Content | 0/0 | ",
                "Choose an analytics tool | Research | 0/0 | Bob",
                "Collect customer quotes | Content, Marketing | 0/4 | ",
                "Design the pricing page | Design | 3/5 | Alice",
                "Move the blog to the new CMS | Development, Content | 6/9 | Alice, Bob",
                "Accessibility audit | Design, Research | 4/4 | Bob",
                "Contact form with spam filter | Development | 0/0 | Alice",
                "Set up the staging environment | Development | 3/3 | Bob",
            ],
            Cards(board).Select(card => string.Join(
                " | ",
                card.Title,
                string.Join(", ", card.LabelIds.Select(id => board.Labels.Single(label => label.Id == id).Name)),
                $"{card.ChecklistDone}/{card.ChecklistTotal}",
                string.Join(", ", board.Members
                    .Where(member => card.AssigneeIds.Contains(member.UserId))
                    .Select(member => member.DisplayName.Split(' ')[0])))));
    }

    [Fact]
    public async Task Due_dates_are_relative_to_the_day_of_seeding()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);

        var cards = Cards(await alice.ReadSeededBoardAsync()).ToArray();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var seeded = cards.Single(card => card.Title == "Design the pricing page").DueDate!.Value.AddDays(-2);
        Assert.InRange(seeded, today.AddDays(-1), today);
        Assert.Equal(
            new Dictionary<string, DateOnly>
            {
                ["Choose an analytics tool"] = seeded.AddDays(14),
                ["Design the pricing page"] = seeded.AddDays(2),
                ["Move the blog to the new CMS"] = seeded.AddDays(-1),
                ["Accessibility audit"] = seeded.AddDays(1),
            },
            cards.Where(card => card.DueDate is not null).ToDictionary(card => card.Title, card => card.DueDate!.Value));
    }

    [Fact]
    public async Task The_pricing_page_card_has_the_description_of_the_reference()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);

        var card = Cards(await alice.ReadSeededBoardAsync()).Single(card => card.Title == "Design the pricing page");

        Assert.Equal(
            "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
            card.Description);
    }

    private static IEnumerable<CardSummary> Cards(BoardDetails board) => board.Lists.SelectMany(list => list.Cards);

    private static Task<string> BodyAsync(HttpResponseMessage response) =>
        response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
}
