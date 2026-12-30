using System.Net.Http.Json;
using TaskBoard.Contracts;
using Xunit;

namespace TaskBoard.IntegrationTests;

public sealed class SeedDataTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Fact]
    public async Task Board_matches_the_table_in_the_task()
    {
        var board = await SeededBoardAsync(await SignInAsync(Alice));
        var labels = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var people = board.Members.ToDictionary(m => m.Id, m => m.Name.Split(' ')[0]);
        var today = DateOnly.FromDateTime(DateTime.Now);

        var actual = board.Lists.SelectMany(list => list.Cards.Select(card => string.Join(" | ",
            list.Name,
            card.Title,
            string.Join(", ", card.LabelIds.Select(id => labels[id])),
            card.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString("+0;-0") : "",
            card.Checklist.Count > 0 ? $"{card.Checklist.Count(i => i.Done)} of {card.Checklist.Count}" : "",
            string.Join(", ", card.AssigneeIds.Select(id => people[id])))));

        Assert.Equal(
            [
                "Backlog | Write the redirect map | Content |  |  | ",
                "Backlog | Choose an analytics tool | Research | +14 |  | Bob",
                "Backlog | Collect customer quotes | Content, Marketing |  | 0 of 4 | ",
                "In progress | Design the pricing page | Design | +2 | 3 of 5 | Alice",
                "In progress | Move the blog to the new CMS | Development, Content | -1 | 6 of 9 | Alice, Bob",
                "Review | Accessibility audit | Design, Research | +1 | 4 of 4 | Bob",
                "Review | Contact form with spam filter | Development |  |  | Alice",
                "Done | Set up the staging environment | Development |  | 3 of 3 | Bob",
            ],
            actual);
    }

    [Theory]
    [InlineData(Alice, "Alice Berg", 1)]
    [InlineData(Bob, "Bob Lind", 1)]
    [InlineData(Carol, "Carol Dahl", 0)]
    public async Task Users_see_their_boards(string email, string name, int boards)
    {
        var client = await SignInAsync(email);

        Assert.Equal(name, (await client.GetFromJsonAsync<UserDto>("/api/auth/me"))!.Name);
        Assert.Equal(boards, (await client.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards"))!.Count);
    }

    [Fact]
    public async Task Alice_owns_the_board_and_Bob_is_a_member()
    {
        var board = await SeededBoardAsync(await SignInAsync(Bob));

        Assert.False(board.IsOwner);
        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Bob Lind", BoardRole.Member)],
            board.Members.Select(m => (m.Name, m.Role)));
    }

    [Fact]
    public async Task Data_survives_a_restart_and_is_not_seeded_again()
    {
        var alice = await SignInAsync(Alice);
        var board = await SeededBoardAsync(alice);
        await ReadBoardAsync(await alice.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new CreateListRequest("Later")));

        await using var restarted = new TaskBoardApp(App.ConnectionString);
        var again = await SignInAsync(Alice, restarted);

        Assert.Single((await again.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards"))!);
        var after = await SeededBoardAsync(again);
        Assert.Equal(["Backlog", "In progress", "Review", "Done", "Later"], after.Lists.Select(l => l.Name));
        Assert.Equal(8, after.Lists.Sum(l => l.Cards.Count));
    }
}
