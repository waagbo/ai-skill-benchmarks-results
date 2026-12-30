using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class ArchiveTests(AppFixture app)
{
    private async Task<(TestBoard Board, Guid Card)> BoardAsync()
    {
        var board = await TestBoard.CreateAsync(app.Server, "To do", "Done");
        var card = await board.AddCardAsync("To do", "Old idea");
        await board.AddCardAsync("To do", "Keep");
        return (board, card);
    }

    private static Task<List<ArchivedCardDto>> ArchiveOfAsync(TestBoard board) =>
        board.Owner.GetAsync<List<ArchivedCardDto>>($"{board.Url}/archive");

    [Fact]
    public async Task A_removed_card_leaves_the_board_and_is_in_the_archive_with_its_list()
    {
        var (board, card) = await BoardAsync();
        using var _ = board;

        (await board.ArchiveAsync(card)).EnsureSuccessStatusCode();

        Assert.Equal(["Keep"], await board.TitlesAsync("To do"));
        var archived = Assert.Single(await ArchiveOfAsync(board));
        Assert.Equal((card, "Old idea", "To do"), (archived.Id, archived.Title, archived.ListName));
        Assert.True((await board.OpenAsync(card)).Archived);
    }

    [Fact]
    public async Task A_restored_card_goes_to_the_bottom_of_its_former_list()
    {
        var (board, card) = await BoardAsync();
        using var _ = board;
        (await board.ArchiveAsync(card)).EnsureSuccessStatusCode();

        (await board.RestoreAsync(card)).EnsureSuccessStatusCode();
        (await board.RestoreAsync(card)).EnsureSuccessStatusCode();

        Assert.Equal(["Keep", "Old idea"], await board.TitlesAsync("To do"));
        Assert.Empty(await ArchiveOfAsync(board));
    }

    [Fact]
    public async Task Restoring_a_card_brings_its_removed_list_back_as_the_last_one()
    {
        var (board, card) = await BoardAsync();
        using var _ = board;
        var other = (await board.CardAsync("Keep")).Id;
        var toDo = (await board.ListAsync("To do")).Id;
        (await board.ArchiveAsync(card)).EnsureSuccessStatusCode();
        (await board.ArchiveAsync(other)).EnsureSuccessStatusCode();

        // Archived cards do not count, so the list can go.
        (await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/lists/{toDo}")).EnsureSuccessStatusCode();
        Assert.All(await ArchiveOfAsync(board), archived => Assert.Equal("To do", archived.ListName));
        (await board.RestoreAsync(card)).EnsureSuccessStatusCode();

        Assert.Equal(["Done", "To do"], (await board.ReadAsync()).Lists.Select(l => l.Name));
        Assert.Equal(["Old idea"], await board.TitlesAsync("To do"));
    }
}
