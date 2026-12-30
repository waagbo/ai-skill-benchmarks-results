using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Tests;

[Trait("Type", "Integration")]
public sealed class BoardApiTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task AnonymousRequests_CannotReadBoardsOrProtectedPages()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var apiResponse = await client.GetAsync("/api/boards");
        var pageResponse = await client.GetAsync("/");
        var loginResponse = await client.GetAsync("/login");

        Assert.Equal(HttpStatusCode.Unauthorized, apiResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, pageResponse.StatusCode);
        Assert.Equal("/login", pageResponse.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task InvalidPassword_IsRejected()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "alice@example.test",
            Password = "wrong"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DevelopmentSeed_AllowsMembersAndHidesBoardFromNonMembers()
    {
        using var factory = CreateFactory();
        using var alice = await SignInAsync(factory, "alice@example.test");
        using var bob = await SignInAsync(factory, "bob@example.test");
        using var carol = await SignInAsync(factory, "carol@example.test");

        var boards = await alice.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards");
        var summary = Assert.Single(boards!, board => board.Name == "Website relaunch");
        var board = await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{summary.Id}");

        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board!.Lists.Select(list => list.Name));
        Assert.Equal(8, board.Lists.Sum(list => list.Cards.Count));
        Assert.Equal(2, board.Members.Count);
        Assert.Equal(5, board.Labels.Count);

        var overdueCard = board.Lists.SelectMany(list => list.Cards)
            .Single(card => card.Title == "Move the blog to the new CMS");
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1), overdueCard.DueDate);
        Assert.Equal(6, overdueCard.Checklist.Count(item => item.IsDone));
        Assert.Equal(9, overdueCard.Checklist.Count);
        Assert.Equal(2, overdueCard.Assignees.Count);

        var bobResponse = await bob.GetAsync($"/api/boards/{summary.Id}");
        var carolResponse = await carol.GetAsync($"/api/boards/{summary.Id}");
        var carolBoards = await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards");

        Assert.Equal(HttpStatusCode.OK, bobResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, carolResponse.StatusCode);
        Assert.DoesNotContain(carolBoards!, candidate => candidate.Id == summary.Id);
    }

    [Fact]
    public async Task Member_CanOrganizeListsAndCards()
    {
        using var factory = CreateFactory();
        using var carol = await SignInAsync(factory, "carol@example.test");
        var board = await CreateBoardAsync(carol, UniqueBoardName());
        var firstList = await AddListAsync(carol, board.Id, "First");
        var secondList = await AddListAsync(carol, board.Id, "Second");
        var firstCard = await AddCardAsync(carol, board.Id, firstList.Id, "First card");
        var secondCard = await AddCardAsync(carol, board.Id, firstList.Id, "Second card");

        var moveWithin = await carol.PutAsJsonAsync(
            $"/api/boards/{board.Id}/cards/{secondCard.Id}/move",
            new MoveCardRequest { ListId = firstList.Id, Position = 0 });
        Assert.Equal(HttpStatusCode.OK, moveWithin.StatusCode);

        var moveAcross = await carol.PutAsJsonAsync(
            $"/api/boards/{board.Id}/cards/{firstCard.Id}/move",
            new MoveCardRequest { ListId = secondList.Id, Position = 0 });
        Assert.Equal(HttpStatusCode.OK, moveAcross.StatusCode);

        var rename = await carol.PutAsJsonAsync(
            $"/api/boards/{board.Id}/lists/{secondList.Id}",
            new UpdateListRequest { Name = "Doing" });
        Assert.Equal(HttpStatusCode.OK, rename.StatusCode);

        var reorder = await carol.PutAsJsonAsync(
            $"/api/boards/{board.Id}/lists/reorder",
            new ReorderListsRequest { ListIds = [secondList.Id, firstList.Id] });
        Assert.Equal(HttpStatusCode.OK, reorder.StatusCode);

        var current = await GetBoardAsync(carol, board.Id);
        var labels = current.Labels.Take(1).Select(label => label.Id).ToList();
        var update = await carol.PutAsJsonAsync(
            $"/api/boards/{board.Id}/cards/{firstCard.Id}",
            new UpdateCardRequest
            {
                Title = "Updated card",
                Description = "All fields",
                ListId = secondList.Id,
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3),
                LabelIds = labels,
                AssigneeIds = [current.Members.Single().Id],
                Checklist = [new ChecklistItemDto { Text = "Check this", IsDone = true }]
            });
        var updateBody = await update.Content.ReadAsStringAsync();
        Assert.True(update.StatusCode == HttpStatusCode.OK, $"Update failed: {(int)update.StatusCode} {updateBody}");

        current = await GetBoardAsync(carol, board.Id);
        Assert.Equal(["Doing", "First"], current.Lists.Select(list => list.Name));
        Assert.Equal("Second card", current.Lists[1].Cards.Single().Title);
        var updated = current.Lists[0].Cards.Single();
        Assert.Equal("Updated card", updated.Title);
        Assert.Equal("All fields", updated.Description);
        Assert.Single(updated.Labels);
        Assert.Single(updated.Assignees);
        Assert.True(updated.Checklist.Single().IsDone);

        var delete = await carol.DeleteAsync($"/api/boards/{board.Id}/cards/{firstCard.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        current = await GetBoardAsync(carol, board.Id);
        Assert.Empty(current.Lists[0].Cards);
    }

    [Fact]
    public async Task OnlyOwner_CanManageMembers()
    {
        using var factory = CreateFactory();
        using var carol = await SignInAsync(factory, "carol@example.test");
        using var bob = await SignInAsync(factory, "bob@example.test");
        var board = await CreateBoardAsync(carol, UniqueBoardName());

        var beforeAdd = await bob.GetAsync($"/api/boards/{board.Id}");
        Assert.Equal(HttpStatusCode.NotFound, beforeAdd.StatusCode);

        var add = await carol.PostAsJsonAsync(
            $"/api/boards/{board.Id}/members",
            new AddMemberRequest { Email = "bob@example.test" });
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await bob.GetAsync($"/api/boards/{board.Id}")).StatusCode);

        var bobAdd = await bob.PostAsJsonAsync(
            $"/api/boards/{board.Id}/members",
            new AddMemberRequest { Email = "alice@example.test" });
        Assert.Equal(HttpStatusCode.Forbidden, bobAdd.StatusCode);

        var bobId = (await bob.GetFromJsonAsync<UserDto>("/api/auth/me"))!.Id;
        var remove = await carol.DeleteAsync($"/api/boards/{board.Id}/members/{bobId}");
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board.Id}")).StatusCode);
    }

    [Fact]
    public async Task CardUpdate_RejectsAnAssigneeWhoIsNotAMember()
    {
        using var factory = CreateFactory();
        using var carol = await SignInAsync(factory, "carol@example.test");
        using var alice = await SignInAsync(factory, "alice@example.test");
        var aliceId = (await alice.GetFromJsonAsync<UserDto>("/api/auth/me"))!.Id;
        var board = await CreateBoardAsync(carol, UniqueBoardName());
        var list = await AddListAsync(carol, board.Id, "List");
        var card = await AddCardAsync(carol, board.Id, list.Id, "Card");

        var response = await carol.PutAsJsonAsync(
            $"/api/boards/{board.Id}/cards/{card.Id}",
            new UpdateCardRequest
            {
                Title = card.Title,
                ListId = list.Id,
                AssigneeIds = [aliceId]
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MutationRequests_RequireTheClientHeader()
    {
        using var factory = CreateFactory();
        using var carol = await SignInAsync(factory, "carol@example.test");
        carol.DefaultRequestHeaders.Remove("X-TaskBoard-Client");

        var mutation = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest { Name = "No header" });
        var read = await carol.GetAsync("/api/boards");

        Assert.Equal(HttpStatusCode.BadRequest, mutation.StatusCode);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Fact]
    public async Task Data_SurvivesAServerRestart()
    {
        var boardName = UniqueBoardName();
        Guid boardId;
        using (var factory = CreateFactory())
        {
            using var carol = await SignInAsync(factory, "carol@example.test");
            boardId = (await CreateBoardAsync(carol, boardName)).Id;
        }

        using (var factory = CreateFactory())
        {
            using var carol = await SignInAsync(factory, "carol@example.test");
            var boards = await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards");
            Assert.Contains(boards!, board => board.Id == boardId && board.Name == boardName);
            Assert.Equal(HttpStatusCode.OK, (await carol.GetAsync($"/api/boards/{boardId}")).StatusCode);
        }
    }

    private WebApplicationFactory<Program> CreateFactory() => new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:taskboard", fixture.ConnectionString);
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static async Task<HttpClient> SignInAsync(WebApplicationFactory<Program> factory, string email)
    {
        var client = CreateClient(factory);
        client.DefaultRequestHeaders.Add("X-TaskBoard-Client", "1");
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = "Passw0rd!"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static async Task<BoardSummaryDto> CreateBoardAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest { Name = name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BoardSummaryDto>())!;
    }

    private static async Task<TaskListDto> AddListAsync(HttpClient client, Guid boardId, string name)
    {
        var response = await client.PostAsJsonAsync($"/api/boards/{boardId}/lists", new CreateListRequest { Name = name });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskListDto>())!;
    }

    private static async Task<CardDto> AddCardAsync(HttpClient client, Guid boardId, Guid listId, string title)
    {
        var response = await client.PostAsJsonAsync($"/api/boards/{boardId}/cards", new CreateCardRequest
        {
            ListId = listId,
            Title = title
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CardDto>())!;
    }

    private static async Task<BoardDto> GetBoardAsync(HttpClient client, Guid boardId)
    {
        var response = await client.GetAsync($"/api/boards/{boardId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BoardDto>())!;
    }

    private static string UniqueBoardName() => $"Test board {Guid.NewGuid():N}";
}
