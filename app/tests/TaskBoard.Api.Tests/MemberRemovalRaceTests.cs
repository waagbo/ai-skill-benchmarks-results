using System.Net;
using System.Net.Http.Json;
using Npgsql;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using TaskBoard.Shared.Members;

namespace TaskBoard.Api.Tests;

public class MemberRemovalRaceTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static async Task<(string Url, BoardDetails Board, Guid Member)> BoardWithCarol(HttpClient owner, string name)
    {
        var created = await owner.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name));
        var url = created.Headers.Location!.ToString();
        await owner.PostAsJsonAsync($"{url}/members", new AddMemberRequest(TaskBoardApp.Carol));
        await owner.PostAsJsonAsync($"{url}/lists", new { Name = "To do" });
        var board = (await owner.GetFromJsonAsync<BoardDetails>(url))!;
        return (url, board, board.Members.Single(m => !m.IsOwner).UserId);
    }

    private static async Task<(string Url, CardFields Fields)> NewCard(HttpClient client, string board, Guid listId)
    {
        var added = await client.PostAsJsonAsync($"{board}/lists/{listId}/cards", new AddCardRequest("Work"));
        var url = added.Headers.Location!.ToString();
        return (url, (await client.GetFromJsonAsync<CardFields>(url))!);
    }

    [Fact]
    public async Task Assigning_a_Member_who_is_being_removed_is_refused()
    {
        var alice = await app.SignInAsync();
        var (url, board, carol) = await BoardWithCarol(alice, "Removal in progress");
        var (card, opened) = await NewCard(alice, url, board.Lists[0].Id);

        // The removal has happened but is not yet committed when the Save arrives.
        await using var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync();
        await using var removal = await connection.BeginTransactionAsync();
        await using (var delete = new NpgsqlCommand("""DELETE FROM "BoardMember" WHERE "BoardId" = $1 AND "UserId" = $2""", connection, removal))
        {
            delete.Parameters.Add(new() { Value = board.Id });
            delete.Parameters.Add(new() { Value = carol });
            Assert.Equal(1, await delete.ExecuteNonQueryAsync());
        }

        var save = alice.PutAsJsonAsync(card, opened with { AssigneeIds = [carol] });
        await Task.Delay(TimeSpan.FromSeconds(1));
        await removal.CommitAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await save).StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_Save_racing_the_removal_of_an_Assignee_is_answered(bool keepAssigned)
    {
        var alice = await app.SignInAsync();
        var (url, board, carol) = await BoardWithCarol(alice, $"Race {keepAssigned}");

        for (var round = 0; round < 40; round++)
        {
            await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest(TaskBoardApp.Carol));
            var (card, opened) = await NewCard(alice, url, board.Lists[0].Id);
            await alice.PutAsJsonAsync(card, opened with { AssigneeIds = [carol] });
            var assigned = (await alice.GetFromJsonAsync<CardFields>(card))!;

            var save = alice.PutAsJsonAsync(card, assigned with { AssigneeIds = keepAssigned ? [carol] : [] });
            var removal = alice.DeleteAsync($"{url}/members/{carol}");

            Assert.Contains((await save).StatusCode,
                new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict, HttpStatusCode.BadRequest });
            Assert.Equal(HttpStatusCode.NoContent, (await removal).StatusCode);
            Assert.Empty((await alice.GetFromJsonAsync<CardFields>(card))!.AssigneeIds);
        }
    }
}
