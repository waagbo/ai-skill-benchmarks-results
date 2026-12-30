using System.Net;
using System.Net.Http.Json;
using TaskBoard.Data.Tests;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class LabelTests(PostgresFixture postgres) : ServerTest(postgres)
{
    [Fact]
    public async Task A_member_can_add_and_rename_labels()
    {
        var label = await ReadAsync<LabelInfo>(
            await Bob.PostAsJsonAsync(Url("labels"), new CreateLabelRequest(" Legal ", LabelColor.Pink), Cancel));
        Assert.Equal(("Legal", LabelColor.Pink), (label.Name, label.Color));

        var renamed = await ReadAsync<LabelInfo>(
            await Bob.PutAsJsonAsync(Url($"labels/{label.Id}"), new RenameLabelRequest("Law"), Cancel));

        Assert.Equal(label with { Name = "Law" }, renamed);
        Assert.Contains(renamed, (await BoardAsync()).Labels);
    }

    [Theory]
    [InlineData("Design")]
    [InlineData("design ")]
    public async Task Two_labels_of_a_board_cannot_share_a_name(string name)
    {
        var content = (await BoardAsync()).Labels.Single(l => l.Name == "Content");

        await AssertStatusAsync(HttpStatusCode.Conflict,
            await Alice.PostAsJsonAsync(Url("labels"), new CreateLabelRequest(name, LabelColor.Teal), Cancel));
        await AssertStatusAsync(HttpStatusCode.Conflict,
            await Alice.PutAsJsonAsync(Url($"labels/{content.Id}"), new RenameLabelRequest(name), Cancel));

        Assert.Equal(5, (await BoardAsync()).Labels.Count);
    }

    [Theory]
    [InlineData("\"Magenta\"")]
    [InlineData("99")]
    [InlineData("null")]
    public async Task A_label_has_one_of_the_colours_of_the_design(string color)
    {
        using var body = new StringContent(
            $$"""{ "name": "Legal", "color": {{color}} }""", System.Text.Encoding.UTF8, "application/json");

        var response = await Alice.PostAsync(Url("labels"), body, Cancel);

        await AssertStatusAsync(HttpStatusCode.BadRequest, response);
        Assert.Equal(5, (await BoardAsync()).Labels.Count);
    }
}
