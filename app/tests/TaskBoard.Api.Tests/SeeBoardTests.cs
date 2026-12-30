using System.Net;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

public class SeeBoardTests(TaskBoardApp app)
{
    [Fact]
    public async Task The_seeded_board_has_the_lists_and_cards_of_TASK_md_in_order()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("bob@example.test");

        var board = await OpenSeededBoardAsync(browser);

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(member => member.Name)); // The Owner first.
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(list => list.Name));

        // The seed counts due dates from its own day, which was yesterday when this run passed midnight.
        var seeded = Card(board, "Design the pricing page").DueDate!.Value.AddDays(-2);
        var today = DateOnly.FromDateTime(DateTime.Today);
        Assert.InRange(seeded, today.AddDays(-1), today);

        // The table of TASK.md: list, card, labels, due, checklist, assigned.
        Assert.Equal(
            [
                "Backlog | Write the redirect map | Content | | |",
                "Backlog | Choose an analytics tool | Research | +14 | | Bob",
                "Backlog | Collect customer quotes | Content, Marketing | | 0 of 4 |",
                "In progress | Design the pricing page | Design | +2 | 3 of 5 | Alice",
                "In progress | Move the blog to the new CMS | Development, Content | -1 | 6 of 9 | Alice, Bob",
                "Review | Accessibility audit | Design, Research | +1 | 4 of 4 | Bob",
                "Review | Contact form with spam filter | Development | | | Alice",
                "Done | Set up the staging environment | Development | | 3 of 3 | Bob",
            ],
            board.Lists.SelectMany(list => list.Cards.Select(card => Row(list, card, seeded))));
    }

    [Fact]
    public async Task Each_of_the_five_labels_has_its_own_colour()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("alice@example.test");

        var board = await OpenSeededBoardAsync(browser);

        var colours = board.Lists.SelectMany(list => list.Cards).SelectMany(card => card.Labels)
            .Select(label => (label.Name, label.Color)).Distinct().Order();
        Assert.Equal(
            [
                ("Content", LabelColor.Purple),
                ("Design", LabelColor.Orange),
                ("Development", LabelColor.Blue),
                ("Marketing", LabelColor.Pink),
                ("Research", LabelColor.Teal),
            ],
            colours);
    }

    [Fact]
    public async Task What_is_archived_does_not_show()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("alice@example.test");
        const string archive = """
            update "Cards" set "ArchivedAt" = now() where "Title" = 'Write the redirect map';
            update "Lists" set "ArchivedAt" = now() where "Name" = 'Done';
            update "ChecklistItems" set "ArchivedAt" = now() where "Text" = 'Review with sales';
            """;

        await app.SqlAsync(archive);
        try
        {
            var board = await OpenSeededBoardAsync(browser);

            Assert.Equal(["Backlog", "In progress", "Review"], board.Lists.Select(list => list.Name));
            Assert.Equal(
                ["Choose an analytics tool", "Collect customer quotes"],
                board.Lists[0].Cards.Select(card => card.Title));
            Assert.Equal(new ChecklistProgress(3, 4), Card(board, "Design the pricing page").Checklist);
        }
        finally
        {
            await app.SqlAsync(archive.Replace("= now()", "= null"));
        }
    }

    [Fact]
    public async Task An_assignee_who_is_no_longer_a_member_does_not_show()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("alice@example.test");
        var bob = UserId("bob@example.test");

        await app.SqlAsync($"""delete from "BoardMembers" where "UserId" = {bob}""");
        try
        {
            var board = await OpenSeededBoardAsync(browser);

            Assert.Equal(["Alice"], FirstNames(Card(board, "Move the blog to the new CMS").Assignees));
            Assert.Empty(Card(board, "Accessibility audit").Assignees);
        }
        finally
        {
            await app.SqlAsync(
                $"""
                insert into "BoardMembers" ("BoardId", "UserId", "Role")
                select "Id", {bob}, 'Member' from "Boards" where "Name" = 'Website relaunch'
                """);
        }
    }

    [Fact]
    public async Task A_board_shows_only_what_is_its_own()
    {
        var (other, list, card, label) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await app.SqlAsync(
            $"""
            insert into "Boards" ("Id", "Name") values ('{other}', 'Office move');
            insert into "BoardMembers" ("BoardId", "UserId", "Role") values ('{other}', {UserId("carol@example.test")}, 'Owner');
            insert into "Lists" ("Id", "BoardId", "Name", "Position") values ('{list}', '{other}', 'To pack', 0);
            insert into "Cards" ("Id", "ListId", "Title", "Description", "Position", "Version")
                values ('{card}', '{list}', 'Order boxes', '', 0, 1);
            insert into "Labels" ("Id", "BoardId", "Name", "Color") values ('{label}', '{other}', 'Urgent', 'Pink');
            insert into "CardLabels" ("CardId", "LabelId", "Position") values ('{card}', '{label}', 0);
            """);
        try
        {
            using var carol = app.NewBrowser();
            await carol.SignInAsync("carol@example.test");
            using var alice = app.NewBrowser();
            await alice.SignInAsync("alice@example.test");

            var others = await carol.ReadAsync<BoardDetails>(ApiRoutes.Board(other));
            var seeded = await OpenSeededBoardAsync(alice);

            Assert.Equal(["Carol Dahl"], others.Members.Select(member => member.Name));
            var onlyList = Assert.Single(others.Lists);
            Assert.Equal("To pack", onlyList.Name);
            var onlyCard = Assert.Single(onlyList.Cards);
            Assert.Equal("Order boxes", onlyCard.Title);
            Assert.Equal("Urgent", Assert.Single(onlyCard.Labels).Name);

            Assert.Equal(["Alice Berg", "Bob Lind"], seeded.Members.Select(member => member.Name));
            Assert.Equal(["Backlog", "In progress", "Review", "Done"], seeded.Lists.Select(l => l.Name));
            var cards = seeded.Lists.SelectMany(l => l.Cards).ToList();
            Assert.Equal(8, cards.Count);
            Assert.DoesNotContain("Order boxes", cards.Select(c => c.Title));
            Assert.DoesNotContain("Urgent", cards.SelectMany(c => c.Labels).Select(l => l.Name));
        }
        finally
        {
            await app.SqlAsync(
                $"""
                delete from "CardLabels" where "CardId" = '{card}';
                delete from "Cards" where "Id" = '{card}';
                delete from "Labels" where "Id" = '{label}';
                delete from "Lists" where "Id" = '{list}';
                delete from "BoardMembers" where "BoardId" = '{other}';
                delete from "Boards" where "Id" = '{other}';
                """);
        }
    }

    [Fact]
    public async Task Lists_and_cards_show_in_the_order_of_their_positions()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("alice@example.test");
        // The first and last list, and the first and last card of Backlog. A second swap undoes the first.
        const string swap = """
            update "Lists" set "Position" = 3 - "Position" where "Name" in ('Backlog', 'Done');
            update "Cards" set "Position" = 2 - "Position"
                where "Title" in ('Write the redirect map', 'Collect customer quotes');
            """;

        await app.SqlAsync(swap);
        try
        {
            var board = await OpenSeededBoardAsync(browser);

            Assert.Equal(["Done", "In progress", "Review", "Backlog"], board.Lists.Select(list => list.Name));
            Assert.Equal(
                ["Collect customer quotes", "Choose an analytics tool", "Write the redirect map"],
                board.Lists[3].Cards.Select(card => card.Title));
        }
        finally
        {
            await app.SqlAsync(swap);
        }
    }

    [Fact]
    public async Task Members_and_assignees_show_the_Owner_first_and_then_by_name()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("alice@example.test");
        var (alice, bob, carol) = (UserId("alice@example.test"), UserId("bob@example.test"), UserId("carol@example.test"));

        // The Owner is now last by name, and the member who joins last is first by name.
        await app.SqlAsync(
            $"""
            update "BoardMembers" set "Role" = 'Member' where "UserId" = {alice};
            update "BoardMembers" set "Role" = 'Owner' where "UserId" = {bob};
            insert into "BoardMembers" ("BoardId", "UserId", "Role")
                select "Id", {carol}, 'Member' from "Boards" where "Name" = 'Website relaunch';
            update "AspNetUsers" set "DisplayName" = 'Aaron Ahl' where "Email" = 'carol@example.test';
            """);
        try
        {
            var board = await OpenSeededBoardAsync(browser);

            Assert.Equal(["Bob Lind", "Aaron Ahl", "Alice Berg"], board.Members.Select(member => member.Name));
            Assert.Equal(["Bob", "Alice"], FirstNames(Card(board, "Move the blog to the new CMS").Assignees));
        }
        finally
        {
            await app.SqlAsync(
                $"""
                update "AspNetUsers" set "DisplayName" = 'Carol Dahl' where "Email" = 'carol@example.test';
                delete from "BoardMembers" where "UserId" = {carol};
                update "BoardMembers" set "Role" = 'Member' where "UserId" = {bob};
                update "BoardMembers" set "Role" = 'Owner' where "UserId" = {alice};
                """);
        }
    }

    [Fact]
    public async Task A_board_carries_what_it_is_filtered_by_descriptions_and_its_labels_by_name()
    {
        using var user = await app.SignInNewUserAsync();
        var board = await BoardSteps.NewBoardAsync(user);
        var list = await BoardSteps.NewListAsync(user, board, "To do");
        var card = await BoardSteps.NewCardAsync(user, board, list, "Move the blog");
        // On no card.
        await BoardSteps.CreatedAsync(
            user, ApiRoutes.Labels(board), new NewLabelRequest(Guid.NewGuid(), "Billing", LabelColor.Teal));
        using var saved = await BoardSteps.ChangeAsync(user, HttpMethod.Put, ApiRoutes.Card(board, card),
            new SaveCardRequest(1, new CardContent(list, "Move the blog", "Keep the old addresses.", null)));
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);

        var shown = await user.ReadAsync<BoardDetails>(ApiRoutes.Board(board));

        Assert.Equal("Keep the old addresses.", Assert.Single(Assert.Single(shown.Lists).Cards).Description);
        Assert.Equal(
            ["Billing", "Content", "Design", "Development", "Marketing", "Research"],
            shown.Labels.Select(label => label.Name));
    }

    /// <summary>The id of a user, as a part of an SQL statement.</summary>
    private static string UserId(string email) => $"""(select "Id" from "AspNetUsers" where "Email" = '{email}')""";

    private static async Task<BoardDetails> OpenSeededBoardAsync(Browser browser)
    {
        var summary = (await browser.ReadAsync<BoardSummary[]>(ApiRoutes.Boards))
            .Single(board => board.Name == "Website relaunch");
        return await browser.ReadAsync<BoardDetails>(ApiRoutes.Board(summary.Id));
    }

    private static CardSummary Card(BoardDetails board, string title) =>
        board.Lists.SelectMany(list => list.Cards).Single(card => card.Title == title);

    private static IEnumerable<string> FirstNames(UserSummary[] users) => users.Select(user => user.Name.Split(' ')[0]);

    private static string Row(ListSummary list, CardSummary card, DateOnly seeded)
    {
        var due = card.DueDate is { } date ? (date.DayNumber - seeded.DayNumber).ToString("+0;-0") : "";
        string[] cells =
        [
            list.Name,
            card.Title,
            string.Join(", ", card.Labels.Select(label => label.Name)),
            due,
            card.Checklist?.ToString() ?? "",
            string.Join(", ", FirstNames(card.Assignees)),
        ];
        return string.Join(" |", cells.Select((cell, i) => i == 0 || cell == "" ? cell : " " + cell));
    }
}
