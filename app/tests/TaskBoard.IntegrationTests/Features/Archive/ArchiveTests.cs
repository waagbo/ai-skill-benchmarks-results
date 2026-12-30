using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Archive;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;
using TaskBoard.IntegrationTests.Infrastructure;

namespace TaskBoard.IntegrationTests.Features.Archive;

public class ArchiveTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_archived_card_leaves_the_board_and_is_kept_across_a_restart()
    {
        var test = await NewAsync();
        var card = await test.AddAsync("Gone", test.First);

        var response = await test.ArchiveAsync(card);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await test.BoardAsync()).Cards);
        Assert.Equal(HttpStatusCode.NotFound, (await test.Client.GetAsync($"{test.Url}/cards/{card}", Cancel)).StatusCode);

        await using var restarted = app.Restart();
        var client = restarted.CreateClient();
        await client.UseFreshAntiforgeryTokenAsync();
        (await client.PostAsJsonAsync("/api/auth/sign-in", new Contracts.Auth.SignInRequest(TaskBoardApp.Alice, TaskBoardApp.Password), Cancel)).EnsureSuccessStatusCode();
        var archived = await client.GetFromJsonAsync<List<ArchivedCard>>($"{test.Url}/archive", Cancel);
        Assert.Equal([new ArchivedCard(card, "Gone", test.First, "First", ListRemoved: false)], archived!);
    }

    [Fact]
    public async Task A_restored_card_returns_to_the_bottom_of_its_old_list_with_its_fields()
    {
        var test = await NewAsync();
        var card = await test.AddAsync("Back", test.First);
        var opened = await test.OpenAsync(card);
        await test.SaveAsync(opened, fields => fields.Description = "Why");
        await test.AddAsync("Below", test.First);
        await test.ArchiveAsync(card);

        // A List that is still there wins over a chosen one.
        var response = await test.RestoreAsync(card, test.Second);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Below", "Back"], await test.TitlesAsync(test.First));
        Assert.Equal("Why", (await test.OpenAsync(card)).Fields.Description);
        Assert.Empty(await test.ArchivedAsync());
    }

    [Fact]
    public async Task A_card_whose_list_is_gone_is_restored_to_a_chosen_list()
    {
        var test = await NewAsync();
        var card = await test.AddAsync("Orphan", test.First);
        await test.AddAsync("There", test.Second);
        await test.ArchiveAsync(card);
        // Archived cards do not stop a List from being removed.
        Assert.Equal(HttpStatusCode.NoContent, (await test.Client.DeleteAsync($"{test.Url}/lists/{test.First}", Cancel)).StatusCode);
        Assert.True(Assert.Single(await test.ArchivedAsync()).ListRemoved);

        Assert.Equal(HttpStatusCode.Conflict, (await test.RestoreAsync(card)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await test.RestoreAsync(card, test.First)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await test.RestoreAsync(card, test.Second)).StatusCode);

        Assert.Equal(["There", "Orphan"], await test.TitlesAsync(test.Second));
    }

    [Fact]
    public async Task A_dialog_opened_before_archiving_cannot_save_even_after_a_restore()
    {
        var test = await NewAsync();
        var card = await test.AddAsync("Original", test.First);
        var opened = await test.OpenAsync(card);
        await test.ArchiveAsync(card);

        var whileArchived = await test.SaveAsync(opened, fields => fields.Title = "Overwrite");
        await test.RestoreAsync(card);
        var afterRestore = await test.SaveAsync(opened, fields => fields.Title = "Overwrite");

        Assert.Equal(HttpStatusCode.Conflict, whileArchived.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, afterRestore.StatusCode);
        Assert.Equal(["Original"], await test.TitlesAsync(test.First));
    }

    [Fact]
    public async Task Repeating_an_archive_or_restore_changes_nothing()
    {
        var test = await NewAsync();
        var card = await test.AddAsync("Twice", test.First);
        await test.AddAsync("Other", test.First);

        Assert.Equal(HttpStatusCode.NoContent, (await test.RestoreAsync(card)).StatusCode);
        Assert.Equal(["Twice", "Other"], await test.TitlesAsync(test.First));
        await test.ArchiveAsync(card);
        Assert.Equal(HttpStatusCode.NoContent, (await test.ArchiveAsync(card)).StatusCode);
        Assert.Single(await test.ArchivedAsync());
    }

    [Fact]
    public async Task The_archive_of_another_board_is_not_found()
    {
        var alices = await NewAsync();
        var card = await alices.AddAsync("Private", alices.First);
        await alices.ArchiveAsync(card);
        var carols = await NewAsync(TaskBoardApp.Carol);

        foreach (var url in new[] { alices.Url, carols.Url })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await carols.Client.PostAsync($"{url}/cards/{card}/archive", null, Cancel)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await carols.Client.PostAsJsonAsync($"{url}/cards/{card}/restore", new RestoreCardRequest(carols.First), Cancel)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await carols.Client.GetAsync($"{alices.Url}/archive", Cancel)).StatusCode);
        Assert.Empty(await carols.ArchivedAsync());
        Assert.Single(await alices.ArchivedAsync());
    }

    private async Task<TestBoard> NewAsync(string user = TaskBoardApp.Alice)
    {
        var client = await app.SignInAsync(user);
        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Archive {Guid.NewGuid():N}"), Cancel);
        var board = (await response.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id;
        var lists = new List<Guid>();
        foreach (var name in new[] { "First", "Second" })
        {
            var added = await client.PostAsJsonAsync($"/api/boards/{board}/lists", new CreateListRequest(name), Cancel);
            lists.Add((await added.Content.ReadFromJsonAsync<ListSummary>(Cancel))!.Id);
        }

        return new TestBoard(client, board, lists[0], lists[1]);
    }

    private sealed record TestBoard(HttpClient Client, Guid Id, Guid First, Guid Second)
    {
        public string Url => $"/api/boards/{Id}";

        public async Task<Guid> AddAsync(string title, Guid list)
        {
            var response = await Client.PostAsJsonAsync($"{Url}/cards", new CreateCardRequest(list, title), Cancel);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<CardSummary>(Cancel))!.Id;
        }

        public async Task<BoardDetail> BoardAsync() => (await Client.GetFromJsonAsync<BoardDetail>(Url, Cancel))!;

        public async Task<IEnumerable<string>> TitlesAsync(Guid list) =>
            (await BoardAsync()).Cards.Where(card => card.ListId == list).Select(card => card.Title);

        public async Task<CardDetail> OpenAsync(Guid card) =>
            (await Client.GetFromJsonAsync<CardDetail>($"{Url}/cards/{card}", Cancel))!;

        public Task<HttpResponseMessage> SaveAsync(CardDetail opened, Action<CardFields> edit)
        {
            var fields = opened.Fields with { };
            edit(fields);
            return Client.PutAsJsonAsync($"{Url}/cards/{opened.Id}", new SaveCardRequest(opened.Version, fields), Cancel);
        }

        public Task<HttpResponseMessage> ArchiveAsync(Guid card) => Client.PostAsync($"{Url}/cards/{card}/archive", null, Cancel);

        public Task<HttpResponseMessage> RestoreAsync(Guid card, Guid? list = null) =>
            Client.PostAsJsonAsync($"{Url}/cards/{card}/restore", new RestoreCardRequest(list), Cancel);

        public async Task<List<ArchivedCard>> ArchivedAsync() =>
            (await Client.GetFromJsonAsync<List<ArchivedCard>>($"{Url}/archive", Cancel))!;
    }
}
