using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class ListTests(Postgres postgres)
{
    private async Task<string> ListUrl(Seeded s, string name) => $"{s.Url}/lists/{(await s.List(name)).Id}";

    [Fact]
    public async Task A_new_list_goes_to_the_right_end_with_its_name_trimmed()
    {
        await using var s = await Seeded.Start(postgres);

        await s.Alice.Post($"{s.Url}/lists", new NameRequest("  Later ")).Read<object>();

        Assert.Equal("Backlog, In progress, Review, Done, Later", await s.ListNames());
    }

    [Fact]
    public async Task A_list_is_renamed_and_the_last_rename_wins()
    {
        await using var s = await Seeded.Start(postgres);
        var url = await ListUrl(s, "Done");

        await s.Alice.Put(url, new NameRequest("Shipped")).Read<object>();
        await (await s.App.SignedIn("bob")).Put(url, new NameRequest("Live")).Read<object>();

        Assert.Equal("Backlog, In progress, Review, Live", await s.ListNames());
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("101")]
    public async Task A_list_name_cannot_be_blank_or_too_long(string name)
    {
        await using var s = await Seeded.Start(postgres);
        name = name == "101" ? new string('x', 101) : name;

        await s.Alice.Post($"{s.Url}/lists", new NameRequest(name)).Refused(HttpStatusCode.BadRequest);
        await s.Alice.Put(await ListUrl(s, "Done"), new NameRequest(name)).Refused(HttpStatusCode.BadRequest);

        Assert.Equal("Backlog, In progress, Review, Done", await s.ListNames());
    }

    [Fact]
    public async Task A_list_moves_left_and_right_and_stays_at_the_end()
    {
        await using var s = await Seeded.Start(postgres);
        var review = await ListUrl(s, "Review");

        await s.Alice.Post($"{review}/move", new MoveListRequest(-1)).Read<object>();
        Assert.Equal("Backlog, Review, In progress, Done", await s.ListNames());

        await s.Alice.Post($"{await ListUrl(s, "Done")}/move", new MoveListRequest(1)).Read<object>();
        await s.Alice.Post($"{review}/move", new MoveListRequest(1)).Read<object>();
        Assert.Equal("Backlog, In progress, Review, Done", await s.ListNames());
    }

    [Fact]
    public async Task A_list_is_removed_only_when_it_has_no_cards_and_archived_cards_do_not_count()
    {
        await using var s = await Seeded.Start(postgres);
        var done = await ListUrl(s, "Done");

        await s.Alice.Delete(done).Refused(HttpStatusCode.Conflict);
        await s.Alice.Delete($"{s.Url}/cards/{(await s.Card("Set up the staging environment")).Id}").Read<object>();
        await s.Alice.Delete(done).Read<object>();

        Assert.Equal("Backlog, In progress, Review", await s.ListNames());
        await s.Alice.Post($"{done}/cards", new TitleRequest("Late")).Refused(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_card_added_to_a_list_goes_to_the_bottom_with_its_title_trimmed()
    {
        await using var s = await Seeded.Start(postgres);

        await s.Alice.Post($"{await ListUrl(s, "Backlog")}/cards", new TitleRequest("  Plan the launch ")).Read<object>();

        Assert.EndsWith("Collect customer quotes, Plan the launch", await s.Titles("Backlog"));
    }

    [Theory]
    [InlineData("  ")]
    [InlineData("201")]
    public async Task A_card_title_cannot_be_blank_or_too_long(string title)
    {
        await using var s = await Seeded.Start(postgres);
        title = title == "201" ? new string('x', 201) : title;

        await s.Alice.Post($"{await ListUrl(s, "Done")}/cards", new TitleRequest(title)).Refused(HttpStatusCode.BadRequest);

        Assert.Single((await s.List("Done")).Cards);
    }

    [Fact]
    public async Task A_list_of_another_board_is_not_found_through_this_board()
    {
        await using var s = await Seeded.Start(postgres);
        var other = await s.Alice.Post("/api/boards", new NameRequest("Other")).Read<BoardSummaryDto>();
        var foreign = (await s.List("Done")).Id;
        var url = $"/api/boards/{other.Id}/lists/{foreign}";

        await s.Alice.Put(url, new NameRequest("Mine")).Refused(HttpStatusCode.NotFound);
        await s.Alice.Delete(url).Refused(HttpStatusCode.NotFound);
        await s.Alice.Post($"{url}/move", new MoveListRequest(1)).Refused(HttpStatusCode.NotFound);
        await s.Alice.Post($"{url}/cards", new TitleRequest("Sneaky")).Refused(HttpStatusCode.NotFound);

        Assert.Equal("Backlog, In progress, Review, Done", await s.ListNames());
        Assert.Single((await s.List("Done")).Cards);
    }

    [Fact]
    public async Task A_card_cannot_be_added_to_a_list_that_is_removed_at_the_same_time()
    {
        await using var s = await Seeded.Start(postgres);
        await s.Alice.Post($"{s.Url}/lists", new NameRequest("Temp")).Read<object>();
        var temp = await ListUrl(s, "Temp");

        var add = s.Alice.Post($"{temp}/cards", new TitleRequest("Racer"));
        var remove = s.Alice.Delete(temp);
        var answers = await Task.WhenAll(add, remove);

        Assert.True((answers[0].StatusCode, answers[1].StatusCode) is
            (HttpStatusCode.NoContent, HttpStatusCode.Conflict) or (HttpStatusCode.NotFound, HttpStatusCode.NoContent),
            $"{(int)answers[0].StatusCode} {(int)answers[1].StatusCode}");
    }
}
