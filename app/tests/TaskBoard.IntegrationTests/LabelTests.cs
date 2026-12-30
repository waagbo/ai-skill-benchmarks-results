using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class LabelTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly TestApp _app = new(postgres);
    private HttpClient _bob = null!;
    private BoardDto _board = null!;

    public async ValueTask InitializeAsync()
    {
        _bob = await _app.SignInAsync(TestApp.Bob);
        _board = await _bob.SeededBoardAsync();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<HttpResponseMessage> AddAsync(string name, LabelColor color = LabelColor.Teal) =>
        _bob.PostAsJsonAsync($"/api/boards/{_board.Id}/labels", new AddLabelRequest(name, color), Ct);

    private Task<HttpResponseMessage> RenameAsync(string label, string name, HttpClient? client = null) =>
        (client ?? _bob).PutAsJsonAsync(
            $"/api/labels/{_board.Labels.Single(l => l.Name == label).Id}", new RenameLabelRequest(name), Ct);

    [Fact]
    public async Task A_member_can_add_a_label()
    {
        var response = await AddAsync(" Legal ", LabelColor.Pink);

        var label = (await response.Content.ReadFromJsonAsync<LabelDto>(Ct))!;
        Assert.Equal(("Legal", LabelColor.Pink), (label.Name, label.Color));
        Assert.Contains(label, (await _bob.BoardAsync(_board.Id)).Labels);
    }

    [Theory]
    [InlineData("design")]
    [InlineData(" DESIGN ")]
    [InlineData("  ")]
    [InlineData("123456789012345678901234567890123456789012345678901")]
    public async Task A_label_name_is_required_unique_and_at_most_50_characters(string name) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await AddAsync(name)).StatusCode);

    [Fact]
    public async Task A_colour_outside_the_design_is_refused() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await AddAsync("Legal", (LabelColor)99)).StatusCode);

    [Fact]
    public async Task A_label_can_be_renamed_and_keeps_its_colour()
    {
        (await RenameAsync("Design", "DESIGN")).EnsureSuccessStatusCode();
        (await RenameAsync("Content", "Copy")).EnsureSuccessStatusCode();

        var labels = (await _bob.BoardAsync(_board.Id)).Labels;
        Assert.Contains(labels, l => l is { Name: "DESIGN", Color: LabelColor.Orange });
        Assert.Contains(labels, l => l is { Name: "Copy", Color: LabelColor.Purple });
    }

    [Fact]
    public async Task A_label_cannot_take_the_name_of_another() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await RenameAsync("Content", "design")).StatusCode);

    [Fact]
    public async Task A_non_member_cannot_add_or_rename_labels()
    {
        var carol = await _app.SignInAsync(TestApp.Carol);

        var add = await carol.PostAsJsonAsync($"/api/boards/{_board.Id}/labels", new AddLabelRequest("x", LabelColor.Blue), Ct);
        var rename = await RenameAsync("Design", "x", carol);

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, rename.StatusCode);
    }
}
