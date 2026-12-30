using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class LabelTests(AppFixture app)
{
    private static Task<HttpResponseMessage> AddAsync(TestBoard board, string name, LabelColor color = LabelColor.Teal) =>
        board.Owner.SendAsync(HttpMethod.Post, $"{board.Url}/labels", new CreateLabelRequest(name, color));

    private static async Task<IEnumerable<(string, LabelColor)>> LabelsAsync(TestBoard board) =>
        (await board.ReadAsync()).Labels.Select(l => (l.Name, l.Color));

    [Fact]
    public async Task A_label_is_added_and_renamed()
    {
        using var board = await TestBoard.CreateAsync(app.Server);
        var id = await (await AddAsync(board, " Bug ", LabelColor.Pink)).IdAsync();

        var response = await board.Owner.SendAsync(
            HttpMethod.Put, $"{board.Url}/labels/{id}", new RenameLabelRequest("Defect"));

        response.EnsureSuccessStatusCode();
        Assert.Equal([("Defect", LabelColor.Pink)], await LabelsAsync(board));
    }

    [Fact]
    public async Task A_name_is_taken_in_any_letter_case_on_its_board_only()
    {
        using var board = await TestBoard.CreateAsync(app.Server);
        using var other = await TestBoard.CreateAsync(app.Server);
        await (await AddAsync(board, "Über")).IdAsync();
        var second = await (await AddAsync(board, "Bug")).IdAsync();

        var added = await AddAsync(board, "üBER");
        var renamed = await board.Owner.SendAsync(
            HttpMethod.Put, $"{board.Url}/labels/{second}", new RenameLabelRequest("über"));
        var ownCase = await board.Owner.SendAsync(
            HttpMethod.Put, $"{board.Url}/labels/{second}", new RenameLabelRequest("BUG"));

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.LabelExists), await added.RefusalAsync());
        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.LabelExists), await renamed.RefusalAsync());
        Assert.Equal(HttpStatusCode.NoContent, ownCase.StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await AddAsync(other, "Bug")).StatusCode);
    }

    [Theory]
    [InlineData("", LabelColor.Teal)]
    [InlineData("123456789012345678901234567890123456789012345678901", LabelColor.Teal)]
    [InlineData("Fine", (LabelColor)7)]
    public async Task A_label_that_breaks_the_limits_is_refused(string name, LabelColor color)
    {
        using var board = await TestBoard.CreateAsync(app.Server);

        var response = await AddAsync(board, name, color);

        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await response.RefusalAsync());
        Assert.Empty(await LabelsAsync(board));
    }

    [Fact]
    public async Task Labels_are_put_on_a_card_in_order_and_taken_off()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var card = await board.AddCardAsync("To do", "Card");
        var a = await (await AddAsync(board, "A")).IdAsync();
        var b = await (await AddAsync(board, "B")).IdAsync();

        await board.SaveAsync(card, (await board.OpenAsync(card)).Unchanged() with { LabelIds = [b, a] });
        Assert.Equal([b, a], (await board.CardAsync("Card")).LabelIds);
        await board.SaveAsync(card, (await board.OpenAsync(card)).Unchanged() with { LabelIds = [a] });
        Assert.Equal([a], (await board.CardAsync("Card")).LabelIds);
    }

    [Fact]
    public async Task A_label_of_another_board_cannot_be_used_or_renamed()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        using var other = await TestBoard.CreateAsync(app.Server);
        var card = await board.AddCardAsync("To do", "Card");
        var foreign = await (await AddAsync(other, "Theirs")).IdAsync();

        var saved = await board.SaveAsync(card, (await board.OpenAsync(card)).Unchanged() with { LabelIds = [foreign] });
        var renamed = await board.Owner.SendAsync(
            HttpMethod.Put, $"{board.Url}/labels/{foreign}", new RenameLabelRequest("Mine"));

        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await saved.RefusalAsync());
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.NotFound), await renamed.RefusalAsync());
    }
}
