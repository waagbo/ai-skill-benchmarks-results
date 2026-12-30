using System.Net;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;
using static TaskBoard.Api.Tests.BoardSteps;

namespace TaskBoard.Api.Tests;

/// <summary>The labels, checklist and assignees of a card, saved with the rest of it.</summary>
public class CardPartsTests(TaskBoardApp app)
{
    [Fact]
    public async Task A_save_stores_the_labels_the_checklist_and_the_assignees_and_the_board_shows_them()
    {
        using var on = await ACardAsync();
        using var member = await app.JoinAsync(on.Board);
        var opened = await on.OpenAsync();
        var (owner, other) = (await MyIdAsync(on.User), await MyIdAsync(member));
        var (design, content) = (Label(opened, "Design"), Label(opened, "Content"));
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());

        await on.SavedAsync(opened with
        {
            Content = opened.Content with
            {
                LabelIds = [design, content],
                Checklist = [new(first, " Draw it ", true), new(second, "Review it", false)],
                AssigneeIds = [other, owner],
            },
        });

        var saved = await on.OpenAsync();
        Assert.Equal(2, saved.Version);
        Assert.Equal([design, content], saved.Content.LabelIds!);
        Assert.Equal([new(first, "Draw it", true), new(second, "Review it", false)], saved.Content.Checklist!);
        Assert.Equal(new[] { owner, other }.Order(), saved.Content.AssigneeIds!);
        var tile = await on.TileAsync();
        Assert.Equal(["Design", "Content"], tile.Labels.Select(label => label.Name));
        Assert.Equal(new ChecklistProgress(1, 2), tile.Checklist);
        Assert.Equal([owner, other], tile.Assignees.Select(assignee => assignee.UserId));
    }

    [Fact]
    public async Task Items_are_ticked_renamed_and_removed_and_a_removed_one_is_kept()
    {
        using var on = await ACardAsync();
        var (first, second, third) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await on.SaveChecklistAsync(new(first, "One", false), new(second, "Two", false), new(third, "Three", false));

        await on.SaveChecklistAsync(new(first, "One", true), new(third, "Third", false));

        var saved = await on.OpenAsync();
        Assert.Equal([new(first, "One", true), new(third, "Third", false)], saved.Content.Checklist!);
        Assert.Equal(new ChecklistProgress(1, 2), (await on.TileAsync()).Checklist);
        Assert.Equal("Two|true", await app.SqlAsync(
            $"""select concat_ws('|', "Text", ("ArchivedAt" is not null)::text) from "ChecklistItems" where "Id" = '{second}'"""));

        await on.SaveChecklistAsync();

        Assert.Null((await on.TileAsync()).Checklist);
        Assert.Equal(3L, await app.SqlAsync(
            $"""select count(*) from "ChecklistItems" where "CardId" = '{on.Card}' and "ArchivedAt" is not null"""));
    }

    [Fact]
    public async Task A_label_and_an_assignee_can_be_taken_off_again()
    {
        using var on = await ACardAsync();
        var opened = await on.OpenAsync();
        var me = opened.Members.Single().UserId;
        await on.SavedAsync(opened with
        {
            Content = opened.Content with { LabelIds = [Label(opened, "Design"), Label(opened, "Content")], AssigneeIds = [me] },
        });
        var saved = await on.OpenAsync();

        await on.SavedAsync(saved with
        {
            Content = saved.Content with { LabelIds = [Label(opened, "Content")], AssigneeIds = [] },
        });

        var tile = await on.TileAsync();
        Assert.Equal(["Content"], tile.Labels.Select(label => label.Name));
        Assert.Empty(tile.Assignees);
    }

    [Theory]
    [InlineData("a label", 3)]
    [InlineData("the order of labels", 3)]
    [InlineData("an item's text", 3)]
    [InlineData("an item's tick", 3)]
    [InlineData("the order of items", 3)]
    [InlineData("an assignee", 3)]
    [InlineData("nothing", 2)]
    [InlineData("space around an item", 2)]
    public async Task The_version_changes_when_and_only_when_a_part_does(string change, int version)
    {
        using var on = await ACardAsync();
        var opened = await on.OpenAsync();
        var me = opened.Members.Single().UserId;
        var (design, content) = (Label(opened, "Design"), Label(opened, "Content"));
        ChecklistItemContent[] items = [new(Guid.NewGuid(), "One", false), new(Guid.NewGuid(), "Two", false)];
        await on.SavedAsync(opened with
        {
            Content = opened.Content with { LabelIds = [design, content], Checklist = items, AssigneeIds = [me] },
        });
        var full = await on.OpenAsync();
        var as_it_is = full.Content;

        await on.SavedAsync(full with
        {
            Content = change switch
            {
                "a label" => as_it_is with { LabelIds = [design] },
                "the order of labels" => as_it_is with { LabelIds = [content, design] },
                "an item's text" => as_it_is with { Checklist = [items[0] with { Text = "1" }, items[1]] },
                "an item's tick" => as_it_is with { Checklist = [items[0] with { Done = true }, items[1]] },
                "the order of items" => as_it_is with { Checklist = [items[1], items[0]] },
                "an assignee" => as_it_is with { AssigneeIds = [] },
                "space around an item" => as_it_is with { Checklist = [items[0] with { Text = " One " }, items[1]] },
                _ => as_it_is,
            },
        });

        Assert.Equal(version, (await on.OpenAsync()).Version);
    }

    [Fact]
    public async Task A_save_on_an_old_version_stores_none_of_the_parts()
    {
        using var on = await ACardAsync();
        var opened = await on.OpenAsync();
        await on.SavedAsync(opened with { Content = opened.Content with { Title = "Theirs" } });
        var before = await on.StoredAsync();

        var refused = await on.SaveAsync(opened with
        {
            Content = opened.Content with
            {
                LabelIds = [Label(opened, "Design")],
                Checklist = [new(Guid.NewGuid(), "Mine", false)],
                AssigneeIds = [opened.Members.Single().UserId],
            },
        });

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("This card has changed since you opened it, so nothing was saved.", await ReasonAsync(refused));
        Assert.Equal(before, await on.StoredAsync());
    }

    [Theory]
    [InlineData("a label of another board", "This label is not on the board.")]
    [InlineData("an unknown label", "This label is not on the board.")]
    [InlineData("a user who is not a member", "Only members of the board can be assigned.")]
    [InlineData("an unknown user", "Only members of the board can be assigned.")]
    [InlineData("an item of another board", "A checklist item is not on this card.")]
    [InlineData("an item of another card", "A checklist item is not on this card.")]
    [InlineData("a removed item", "A checklist item is not on this card.")]
    [InlineData("an item without an id", "A checklist item is not on this card.")]
    [InlineData("an item twice", "A checklist item is not on this card.")]
    public async Task A_save_that_names_what_is_not_there_to_name_is_refused_whole(string what, string reason)
    {
        using var on = await ACardAsync();
        using var theirs = await ACardAsync();
        var removed = new ChecklistItemContent(Guid.NewGuid(), "Removed", false);
        await on.SaveChecklistAsync(removed);
        await on.SaveChecklistAsync();
        var elsewhere = new ChecklistItemContent(Guid.NewGuid(), "Theirs", false);
        await theirs.SaveChecklistAsync(elsewhere);
        var neighbour = await NewCardAsync(on.User, on.Board, on.List, "Next to it");
        var beside = new ChecklistItemContent(Guid.NewGuid(), "Next to it", false);
        var next = await on.User.ReadAsync<CardDetails>(ApiRoutes.Card(on.Board, neighbour));
        await ChangeAsync(on.User, HttpMethod.Put, ApiRoutes.Card(on.Board, neighbour),
            new SaveCardRequest(next.Version, next.Content with { Checklist = [beside] }));
        var opened = await on.OpenAsync();
        var theirCard = await theirs.OpenAsync();
        var content = opened.Content with { Title = "Mine" };
        var before = await on.StoredAsync();
        var theirsBefore = await theirs.StoredAsync();

        var refused = await on.SaveAsync(opened with
        {
            Content = what switch
            {
                "a label of another board" => content with { LabelIds = [Label(theirCard, "Design")] },
                "an unknown label" => content with { LabelIds = [Guid.NewGuid()] },
                "a user who is not a member" => content with { AssigneeIds = [theirCard.Members.Single().UserId] },
                "an unknown user" => content with { AssigneeIds = [Guid.NewGuid()] },
                "an item of another board" => content with { Checklist = [elsewhere with { Text = "Taken" }] },
                "an item of another card" => content with { Checklist = [beside with { Text = "Taken" }] },
                "a removed item" => content with { Checklist = [removed] },
                "an item without an id" =>
                    content with { Checklist = [new ChecklistItemContent(Guid.Empty, "New", false)] },
                _ => content with { Checklist = [removed with { Id = beside.Id }, removed with { Id = beside.Id }] },
            },
        });

        Assert.Equal((HttpStatusCode.BadRequest, reason), (refused.StatusCode, await ReasonAsync(refused)));
        Assert.Equal(before, await on.StoredAsync());
        Assert.Equal(theirsBefore, await theirs.StoredAsync());
    }

    [Theory]
    [InlineData("   ", "Enter a checklist item.")]
    [InlineData(null, "Enter a checklist item.")]
    [InlineData("a\0b", "The checklist item has a character that cannot be stored.")]
    [InlineData("201", "A checklist item can have at most 200 characters.")]
    public async Task A_checklist_item_that_cannot_be_stored_is_refused(string? text, string reason)
    {
        using var on = await ACardAsync();
        var opened = await on.OpenAsync();
        text = text == "201" ? new string('x', 201) : text;
        var before = await on.StoredAsync();

        var refused = await on.SaveAsync(opened with
        {
            Content = opened.Content with
            {
                Title = "Mine",
                Checklist = [new(Guid.NewGuid(), "Fine", false), new(Guid.NewGuid(), text, false)],
            },
        });

        Assert.Equal((HttpStatusCode.BadRequest, reason), (refused.StatusCode, await ReasonAsync(refused)));
        Assert.Equal(before, await on.StoredAsync());
        await on.SaveChecklistAsync(
            new ChecklistItemContent(Guid.NewGuid(), string.Concat(Enumerable.Repeat("🙂", 200)), false));
    }

    [Fact]
    public async Task The_assignment_of_a_removed_member_is_hidden_and_survives_a_save_in_between()
    {
        using var on = await ACardAsync();
        using var member = await app.JoinAsync(on.Board);
        var them = await MyIdAsync(member);
        var opened = await on.OpenAsync();
        await on.SavedAsync(opened with { Content = opened.Content with { AssigneeIds = [them] } });
        var while_a_member = await on.OpenAsync();

        await app.SqlAsync($"""delete from "BoardMembers" where "BoardId" = '{on.Board}' and "UserId" = '{them}'""");

        var hidden = await on.OpenAsync();
        Assert.Empty(hidden.Content.AssigneeIds!);
        Assert.DoesNotContain(hidden.Members, m => m.UserId == them);
        // Opened before the removal and saved after it, unchanged: that is no change.
        await on.SavedAsync(while_a_member);
        Assert.Equal(2, (await on.OpenAsync()).Version);
        await on.SavedAsync(hidden with { Content = hidden.Content with { Title = "Saved in between" } });
        // A save that was opened before and still names them is stored, too.
        var again = await on.OpenAsync();
        await on.SavedAsync(again with { Content = again.Content with { Description = "More", AssigneeIds = [them] } });

        await app.SqlAsync(
            $"""insert into "BoardMembers" ("BoardId", "UserId", "Role") values ('{on.Board}', '{them}', 'Member')""");

        var back = await on.OpenAsync();
        Assert.Equal([them], back.Content.AssigneeIds!);
        Assert.Equal([them], (await on.TileAsync()).Assignees.Select(a => a.UserId));
    }

    private static Guid Label(CardDetails card, string name) => card.Labels.Single(label => label.Name == name).Id;

    private static async Task<Guid> MyIdAsync(Browser user) =>
        (await user.ReadAsync<SessionInfo>(ApiRoutes.Session)).UserId;

    private async Task<OnCard> ACardAsync()
    {
        var user = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(user);
        var list = await NewListAsync(user, board, "To do");
        return new(app, user, board, list, await NewCardAsync(user, board, list, "A card"));
    }

    /// <summary>A card of a board of its own, and its Owner signed in.</summary>
    private sealed record OnCard(TaskBoardApp App, Browser User, Guid Board, Guid List, Guid Card) : IDisposable
    {
        private string Route => ApiRoutes.Card(Board, Card);

        public Task<CardDetails> OpenAsync() => User.ReadAsync<CardDetails>(Route);

        /// <summary>Saves the content on the version it names.</summary>
        public Task<HttpResponseMessage> SaveAsync(CardDetails card) =>
            ChangeAsync(User, HttpMethod.Put, Route, new SaveCardRequest(card.Version, card.Content));

        public async Task SavedAsync(CardDetails card) =>
            Assert.Equal(HttpStatusCode.NoContent, (await SaveAsync(card)).StatusCode);

        public async Task SaveChecklistAsync(params ChecklistItemContent[] items)
        {
            var card = await OpenAsync();
            await SavedAsync(card with { Content = card.Content with { Checklist = items } });
        }

        public async Task<CardSummary> TileAsync() =>
            (await User.ReadAsync<BoardDetails>(ApiRoutes.Board(Board))).Lists
                .SelectMany(list => list.Cards).Single(card => card.Id == Card);

        /// <summary>The card's row and every row of its parts.</summary>
        public Task<object?> StoredAsync() => App.SqlAsync(
            $"""
            select concat_ws(E'\n',
                (select row_to_json(c)::text from "Cards" c where "Id" = '{Card}'),
                (select string_agg(row_to_json(l)::text, ',' order by "LabelId") from "CardLabels" l where "CardId" = '{Card}'),
                (select string_agg(row_to_json(i)::text, ',' order by "Id") from "ChecklistItems" i where "CardId" = '{Card}'),
                (select string_agg(row_to_json(a)::text, ',' order by "UserId") from "CardAssignees" a where "CardId" = '{Card}'))
            """);

        public void Dispose() => User.Dispose();
    }
}
