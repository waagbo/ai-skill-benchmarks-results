using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class BoardTests(AppFixture app)
{
    [Theory]
    [InlineData(AppFixture.Alice)]
    [InlineData(AppFixture.Bob)]
    public async Task Members_see_the_seeded_board(string email)
    {
        var client = await app.SignInAsync(email);

        var boards = await client.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards");

        Assert.Contains(boards!, b => b.Name == "Website relaunch");
    }

    [Fact]
    public async Task Carol_sees_no_board_and_is_refused_the_seeded_one()
    {
        // A database of its own: other tests give Carol boards in the shared one.
        using var fresh = app.WithEmptyDatabase("Development");
        var alice = await fresh.SignInAsync(AppFixture.Alice);
        var board = await alice.SeededBoardAsync();
        var carol = await fresh.SignInAsync(AppFixture.Carol);

        Assert.Empty((await carol.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/boards/{board.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fresh.CreateClient().GetAsync($"/api/boards/{board.Id}")).StatusCode);
    }

    [Fact]
    public async Task The_seeded_board_matches_the_table_in_the_task()
    {
        // A database of its own, because other tests change the shared board.
        using var fresh = app.WithEmptyDatabase("Development");
        var client = await fresh.SignInAsync(AppFixture.Alice);

        var board = await client.SeededBoardAsync();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var labels = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var people = board.Members.ToDictionary(m => m.Id, m => m.Name.Split(' ')[0]);
        var rows = board.Lists.SelectMany(list => list.Cards.Select(card => string.Join('|',
            list.Name,
            card.Title,
            string.Join(',', card.LabelIds.Select(id => labels[id])),
            card.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
            card.Checklist.Count == 0 ? "" : $"{card.Checklist.Count(i => i.Done)} of {card.Checklist.Count}",
            string.Join(',', card.AssigneeIds.Select(id => people[id])))));

        Assert.Equal(
            [
                "Backlog|Write the redirect map|Content|||",
                "Backlog|Choose an analytics tool|Research|14||Bob",
                "Backlog|Collect customer quotes|Content,Marketing||0 of 4|",
                "In progress|Design the pricing page|Design|2|3 of 5|Alice",
                "In progress|Move the blog to the new CMS|Development,Content|-1|6 of 9|Alice,Bob",
                "Review|Accessibility audit|Design,Research|1|4 of 4|Bob",
                "Review|Contact form with spam filter|Development|||Alice",
                "Done|Set up the staging environment|Development||3 of 3|Bob",
            ],
            rows);
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], board.Labels.Select(l => l.Name));
        Assert.True(board.IsOwner);
        Assert.Equal("Alice Berg", board.Members.Single(m => m.IsOwner).Name);
    }

    [Fact]
    public async Task Seeding_again_adds_nothing()
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        var before = (await client.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards"))!.Count(b => b.Name == "Website relaunch");

        using var scope = app.Services.CreateScope();
        await Seeder.SeedAsync(
            scope.ServiceProvider.GetRequiredService<AppDbContext>(),
            scope.ServiceProvider.GetRequiredService<UserManager<User>>(),
            DateOnly.FromDateTime(DateTime.Now));

        var after = (await client.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards"))!.Count(b => b.Name == "Website relaunch");
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task A_new_board_is_empty_and_belongs_to_its_creator_only()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var bob = await app.SignInAsync(AppFixture.Bob);

        var board = await alice.CreateBoardAsync("  Planning  ");

        Assert.Equal("Planning", board.Name);
        Assert.True(board.IsOwner);
        Assert.Empty(board.Lists);
        Assert.Empty(board.Labels);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board.Id}")).StatusCode);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_board_needs_a_name(string? name)
    {
        var client = await app.SignInAsync(AppFixture.Alice);

        var response = await client.PostAsJsonAsync("/api/boards", new NameRequest(name!));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
