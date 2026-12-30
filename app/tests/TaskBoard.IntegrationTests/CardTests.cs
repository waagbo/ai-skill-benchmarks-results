using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class CardTests(PostgresServer postgres)
{
    private async Task<(Team Team, Guid Backlog, Guid Done, Guid Card)> BoardWithCardAsync()
    {
        var team = await Team.CreateAsync(postgres);
        var backlog = await team.CreateListAsync("Backlog");
        var done = await team.CreateListAsync("Done");
        var card = await team.CreateCardAsync(backlog, "Write the redirect map");
        return (team, backlog, done, card);
    }

    [Fact]
    public async Task Save_stores_every_field_of_the_card()
    {
        var (team, _, _, card) = await BoardWithCardAsync();
        await using var __ = team;
        var label = Guid.NewGuid();
        await (await team.Bob.PostAsync($"{team.Url}/labels", new CreateLabelRequest(label, "Design", LabelColor.Orange))).AssertDoneAsync();
        var item = new ChecklistItemDto(Guid.NewGuid(), "  Compare layouts ", true);

        var edit = await team.EditAsync(card, r => r with
        {
            Title = " Redirects ",
            Description = "Old address to new address.\n",
            DueDate = new DateOnly(2030, 1, 31),
            LabelIds = [label],
            AssigneeIds = [team.BobId, team.AliceId],
            Checklist = [item],
        });
        await (await team.SaveAsync(card, edit, team.Bob)).AssertDoneAsync();

        var saved = await team.CardAsync(card);
        Assert.Equal("Redirects", saved.Title);
        Assert.Equal("Old address to new address.\n", saved.Description);
        Assert.Equal(new DateOnly(2030, 1, 31), saved.DueDate);
        Assert.Equal([label], saved.LabelIds);
        Assert.Equal([team.AliceId, team.BobId], saved.AssigneeIds);
        Assert.Equal([item with { Text = "Compare layouts" }], saved.Checklist);

        await (await team.SaveAsync(card, await team.EditAsync(card, r => r with { DueDate = null, LabelIds = [], AssigneeIds = [] }))).AssertDoneAsync();
        var cleared = await team.CardAsync(card);
        Assert.Null(cleared.DueDate);
        Assert.Empty(cleared.LabelIds);
        Assert.Empty(cleared.AssigneeIds);
    }

    [Fact]
    public async Task A_checklist_item_that_is_null_is_refused_as_invalid()
    {
        var (team, _, _, card) = await BoardWithCardAsync();
        await using var __ = team;

        var response = await team.SaveAsync(card, await team.EditAsync(card, r => r with { Checklist = [null!] }));

        await response.AssertRefusedAsync(HttpStatusCode.BadRequest, "invalid");
    }

    [Fact]
    public async Task Checklist_items_are_added_ticked_renamed_and_removed_and_a_new_one_goes_last()
    {
        var (team, _, _, card) = await BoardWithCardAsync();
        await using var __ = team;
        var (one, two) = (new ChecklistItemDto(Guid.NewGuid(), "One", false), new ChecklistItemDto(Guid.NewGuid(), "Two", false));
        await (await team.SaveAsync(card, await team.EditAsync(card, r => r with { Checklist = [one, two] }))).AssertDoneAsync();

        var three = new ChecklistItemDto(Guid.NewGuid(), "Three", false);
        await (await team.SaveAsync(card, await team.EditAsync(card, r => r with { Checklist = [two with { Text = "2", Done = true }, three] }))).AssertDoneAsync();

        Assert.Equal([two with { Text = "2", Done = true }, three], (await team.CardAsync(card)).Checklist);
    }

    [Fact]
    public async Task Choosing_another_list_puts_the_card_at_its_bottom()
    {
        var (team, backlog, done, card) = await BoardWithCardAsync();
        await using var __ = team;
        await team.CreateCardAsync(done, "Staging");
        await team.CreateCardAsync(backlog, "Quotes");

        await (await team.SaveAsync(card, await team.EditAsync(card, r => r with { ListId = done }))).AssertDoneAsync();

        Assert.Equal("Backlog: Quotes | Done: Staging, Write the redirect map", await team.PictureAsync());
    }

    [Fact]
    public async Task Saving_without_changing_the_list_keeps_the_place_of_the_card()
    {
        var (team, backlog, _, card) = await BoardWithCardAsync();
        await using var __ = team;
        await team.CreateCardAsync(backlog, "Quotes");

        await (await team.SaveAsync(card, await team.EditAsync(card, r => r with { Title = "Redirects" }))).AssertDoneAsync();

        Assert.Equal("Backlog: Redirects, Quotes | Done:", await team.PictureAsync());
    }

    [Fact]
    public async Task Saving_a_card_that_someone_else_changed_is_refused()
    {
        var (team, _, _, card) = await BoardWithCardAsync();
        await using var __ = team;
        var alices = await team.EditAsync(card, r => r with { Title = "Alice's" });
        await (await team.SaveAsync(card, await team.EditAsync(card, r => r with { Title = "Bob's" }), team.Bob)).AssertDoneAsync();

        var response = await team.SaveAsync(card, alices);

        await response.AssertRefusedAsync(HttpStatusCode.Conflict, "card_changed");
        Assert.Equal("Bob's", (await team.CardAsync(card)).Title);
    }

    [Fact]
    public async Task Other_cards_moving_around_a_card_do_not_count_as_changing_it()
    {
        var (team, backlog, done, card) = await BoardWithCardAsync();
        await using var __ = team;
        var other = await team.CreateCardAsync(backlog, "Quotes");
        var alices = await team.EditAsync(card, r => r with { Title = "Alice's" });
        await (await team.SaveAsync(other, await team.EditAsync(other, r => r with { ListId = done }))).AssertDoneAsync();
        await team.CreateCardAsync(backlog, "New");

        await (await team.SaveAsync(card, alices)).AssertDoneAsync();
    }

    [Fact]
    public async Task The_same_save_sent_again_after_a_lost_answer_succeeds_once()
    {
        var (team, _, _, card) = await BoardWithCardAsync();
        await using var __ = team;
        var edit = await team.EditAsync(card, r => r with { Checklist = [new(Guid.NewGuid(), "One", false)] });

        await (await team.SaveAsync(card, edit)).AssertDoneAsync();
        await (await team.SaveAsync(card, edit)).AssertDoneAsync();

        var saved = await team.CardAsync(card);
        Assert.Single(saved.Checklist);
        Assert.Equal(edit.Version + 1, saved.Version);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(201, 0, 0)]
    [InlineData(1, 10_001, 0)]
    [InlineData(1, 0, 201)]
    public async Task Titles_descriptions_and_items_have_limits(int title, int description, int item)
    {
        var (team, _, _, card) = await BoardWithCardAsync();
        await using var __ = team;

        var edit = await team.EditAsync(card, r => r with
        {
            Title = new string('t', title),
            Description = new string('d', description),
            Checklist = item == 0 ? [] : [new(Guid.NewGuid(), new string('i', item), false)],
        });

        await (await team.SaveAsync(card, edit)).AssertRefusedAsync(HttpStatusCode.BadRequest, "invalid");
    }

    [Fact]
    public async Task The_longest_allowed_texts_are_stored()
    {
        var (team, _, _, card) = await BoardWithCardAsync();
        await using var __ = team;
        var edit = await team.EditAsync(card, r => r with
        {
            Title = new string('t', 200),
            Description = new string('d', 10_000),
            Checklist = [new(Guid.NewGuid(), new string('i', 200), false)],
        });

        await (await team.SaveAsync(card, edit)).AssertDoneAsync();
    }

    [Fact]
    public async Task Labels_lists_members_and_items_of_another_board_are_refused()
    {
        var (team, _, _, card) = await BoardWithCardAsync();
        await using var __ = team;

        var other = await team.Alice.CreateBoardAsync("Other");
        var foreignList = Guid.NewGuid();
        await (await team.Alice.PostAsync($"/api/boards/{other}/lists", new CreateListRequest(foreignList, "Theirs"))).AssertDoneAsync();
        var foreignLabel = Guid.NewGuid();
        await (await team.Alice.PostAsync($"/api/boards/{other}/labels", new CreateLabelRequest(foreignLabel, "Theirs", LabelColor.Teal))).AssertDoneAsync();
        var foreignCard = Guid.NewGuid();
        var foreignItem = new ChecklistItemDto(Guid.NewGuid(), "Theirs", false);
        await (await team.Alice.PostAsync($"/api/boards/{other}/lists/{foreignList}/cards", new CreateCardRequest(foreignCard, "Theirs"))).AssertDoneAsync();
        await (await team.Alice.PutAsync($"/api/boards/{other}/cards/{foreignCard}",
            new UpdateCardRequest(Guid.NewGuid(), 0, "Theirs", "", foreignList, null, [], [], [foreignItem]))).AssertDoneAsync();

        foreach (var edit in new[]
        {
            await team.EditAsync(card, r => r with { ListId = foreignList }),
            await team.EditAsync(card, r => r with { LabelIds = [foreignLabel] }),
            await team.EditAsync(card, r => r with { AssigneeIds = [team.CarolId] }),
            await team.EditAsync(card, r => r with { Checklist = [foreignItem] }),
        })
        {
            await (await team.SaveAsync(card, edit)).AssertRefusedAsync(HttpStatusCode.NotFound, "not_found");
        }

        // A card of another board cannot be reached through this board's address.
        await (await team.Alice.PutAsync($"{team.Url}/cards/{foreignCard}", await team.EditAsync(card))).AssertRefusedAsync(HttpStatusCode.NotFound, "not_found");
        await (await team.Alice.PostAsync($"{team.Url}/lists/{foreignList}/cards", new CreateCardRequest(Guid.NewGuid(), "x"))).AssertRefusedAsync(HttpStatusCode.NotFound, "not_found");
        await (await team.Alice.PutAsync($"{team.Url}/labels/{foreignLabel}/name", new RenameRequest("x", "Theirs"))).AssertRefusedAsync(HttpStatusCode.NotFound, "not_found");
        await (await team.Alice.RemoveAsync($"{team.Url}/lists/{foreignList}")).AssertRefusedAsync(HttpStatusCode.NotFound, "not_found");
        await (await team.Alice.PutAsync($"{team.Url}/lists/{foreignList}/position", new MoveListRequest(0))).AssertRefusedAsync(HttpStatusCode.NotFound, "not_found");
        await (await team.Alice.PutAsync($"{team.Url}/lists/{foreignList}/name", new RenameRequest("x", "Theirs"))).AssertRefusedAsync(HttpStatusCode.NotFound, "not_found");
        Assert.Equal("Write the redirect map", (await team.CardAsync(card)).Title);
    }

    [Fact]
    public async Task Removing_a_member_unassigns_them_and_counts_as_a_change_to_the_card()
    {
        var (team, _, _, card) = await BoardWithCardAsync();
        await using var __ = team;
        await (await team.SaveAsync(card, await team.EditAsync(card, r => r with { AssigneeIds = [team.AliceId, team.BobId] }))).AssertDoneAsync();
        var stale = await team.EditAsync(card, r => r with { Title = "Stale" });

        await (await team.Alice.RemoveAsync($"{team.Url}/members/{team.BobId}")).AssertDoneAsync();

        Assert.Equal([team.AliceId], (await team.CardAsync(card)).AssigneeIds);
        await (await team.SaveAsync(card, stale)).AssertRefusedAsync(HttpStatusCode.Conflict, "card_changed");
    }
}
