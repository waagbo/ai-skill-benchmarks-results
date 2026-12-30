using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using static TaskBoard.Api.Tests.TestCards;

namespace TaskBoard.Api.Tests;

public class CardLabelTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static Guid LabelId(BoardDetails board, string name) => board.Labels.Single(l => l.Name == name).Id;

    private static string LabelsOn(BoardDetails board, string title) => string.Join(", ",
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title)
            .LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name));

    [Fact]
    public async Task The_seeded_Cards_have_their_Labels()
    {
        var board = await SeededBoard(await app.SignInAsync());

        Assert.Equal("Content", LabelsOn(board, "Write the redirect map"));
        Assert.Equal("Research", LabelsOn(board, "Choose an analytics tool"));
        Assert.Equal("Content, Marketing", LabelsOn(board, "Collect customer quotes"));
        Assert.Equal("Design", LabelsOn(board, "Design the pricing page"));
        Assert.Equal("Development, Content", LabelsOn(board, "Move the blog to the new CMS"));
        Assert.Equal("Design, Research", LabelsOn(board, "Accessibility audit"));
        Assert.Equal("Development", LabelsOn(board, "Contact form with spam filter"));
        Assert.Equal("Development", LabelsOn(board, "Set up the staging environment"));
    }

    [Fact]
    public async Task Save_adds_and_removes_Labels_in_the_order_given()
    {
        var client = await app.SignInAsync(TaskBoardApp.Bob);
        var board = await SeededBoard(client);
        var (url, opened) = await NewOpenedCard(client, "Tagged");
        Guid[] first = [LabelId(board, "Research"), LabelId(board, "Design")];

        var response = await client.PutAsJsonAsync(url, opened with { LabelIds = [.. first] });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await Open(client, url);
        Assert.Equal(first, saved.LabelIds);
        Assert.Equal("Research, Design", LabelsOn(await SeededBoard(client), "Tagged"));

        await client.PutAsJsonAsync(url, saved with { LabelIds = [LabelId(board, "Content"), LabelId(board, "Design")] });

        Assert.Equal("Content, Design", LabelsOn(await SeededBoard(client), "Tagged"));
    }

    [Fact]
    public async Task Changing_only_the_Labels_counts_as_a_change_to_the_Card()
    {
        var client = await app.SignInAsync();
        var board = await SeededBoard(client);
        var (url, opened) = await NewOpenedCard(client, "Contested");
        await client.PutAsJsonAsync(url, opened with { LabelIds = [LabelId(board, "Design")] });

        var response = await client.PutAsJsonAsync(url, opened with { Title = "Stale" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A_Card_cannot_get_a_Label_of_another_Board()
    {
        var client = await app.SignInAsync();
        var board = await SeededBoard(client);
        var created = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Other"));
        var other = (await client.GetFromJsonAsync<BoardDetails>(created.Headers.Location))!;
        var (url, opened) = await NewOpenedCard(client, "Ours");

        var response = await client.PutAsJsonAsync(url,
            opened with { Title = "Theirs", LabelIds = [other.Labels[0].Id] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var now = await Open(client, url);
        Assert.Equal("Ours", now.Title);
        Assert.Empty(now.LabelIds);
    }
}
