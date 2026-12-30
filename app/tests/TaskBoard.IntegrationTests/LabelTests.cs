using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class LabelTests(PostgresServer postgres)
{
    private static async Task<Guid> CreateLabelAsync(Team team, string name, LabelColor color = LabelColor.Blue)
    {
        var id = Guid.NewGuid();
        await (await team.Bob.PostAsync($"{team.Url}/labels", new CreateLabelRequest(id, name, color))).AssertDoneAsync();
        return id;
    }

    [Fact]
    public async Task Members_create_and_rename_the_labels_of_a_board_and_the_colour_stays()
    {
        await using var team = await Team.CreateAsync(postgres);
        Assert.Empty((await team.Alice.BoardAsync(team.Board)).Labels);

        var id = await CreateLabelAsync(team, "  Design ", LabelColor.Orange);
        await (await team.Bob.PutAsync($"{team.Url}/labels/{id}/name", new RenameRequest("UX", "Design"))).AssertDoneAsync();

        Assert.Equal(new LabelDto(id, "UX", LabelColor.Orange), Assert.Single((await team.Alice.BoardAsync(team.Board)).Labels));
    }

    [Fact]
    public async Task Label_names_are_unique_on_a_board_ignoring_case()
    {
        await using var team = await Team.CreateAsync(postgres);
        await CreateLabelAsync(team, "Design");
        var other = await CreateLabelAsync(team, "Content");

        var create = await team.Bob.PostAsync($"{team.Url}/labels", new CreateLabelRequest(Guid.NewGuid(), "DESIGN", LabelColor.Pink));
        var rename = await team.Bob.PutAsync($"{team.Url}/labels/{other}/name", new RenameRequest("design", "Content"));

        await create.AssertRefusedAsync(HttpStatusCode.Conflict, "label_exists");
        await rename.AssertRefusedAsync(HttpStatusCode.Conflict, "label_exists");
        // Changing only the case of its own name is fine.
        await (await team.Bob.PutAsync($"{team.Url}/labels/{other}/name", new RenameRequest("CONTENT", "Content"))).AssertDoneAsync();
    }

    [Fact]
    public async Task The_same_label_created_twice_at_the_same_moment_exists_once()
    {
        await using var team = await Team.CreateAsync(postgres);

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
            team.Bob.PostAsync($"{team.Url}/labels", new CreateLabelRequest(Guid.NewGuid(), "Design", LabelColor.Orange))));

        Assert.Single(responses, r => r.IsSuccessStatusCode);
        Assert.All(responses.Where(r => !r.IsSuccessStatusCode), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        Assert.Single((await team.Alice.BoardAsync(team.Board)).Labels);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public async Task A_label_name_has_1_to_30_characters(int length)
    {
        await using var team = await Team.CreateAsync(postgres);

        var response = await team.Alice.PostAsync($"{team.Url}/labels", new CreateLabelRequest(Guid.NewGuid(), new string('x', length), LabelColor.Blue));

        await response.AssertRefusedAsync(HttpStatusCode.BadRequest, "invalid");
    }

    [Fact]
    public async Task A_colour_outside_the_five_is_refused()
    {
        await using var team = await Team.CreateAsync(postgres);

        var response = await team.Alice.PostAsync($"{team.Url}/labels", new CreateLabelRequest(Guid.NewGuid(), "Red", (LabelColor)7));

        await response.AssertRefusedAsync(HttpStatusCode.BadRequest, "invalid");
    }

    [Fact]
    public async Task Renaming_a_label_that_someone_else_has_renamed_is_refused()
    {
        await using var team = await Team.CreateAsync(postgres);
        var id = await CreateLabelAsync(team, "Design");
        await (await team.Alice.PutAsync($"{team.Url}/labels/{id}/name", new RenameRequest("UX", "Design"))).AssertDoneAsync();

        var response = await team.Bob.PutAsync($"{team.Url}/labels/{id}/name", new RenameRequest("Art", "Design"));

        await response.AssertRefusedAsync(HttpStatusCode.Conflict, "name_changed");
    }
}
