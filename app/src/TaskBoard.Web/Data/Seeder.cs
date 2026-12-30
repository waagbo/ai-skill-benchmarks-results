using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

/// <summary>The development data from TASK.md. Only ever called in Development.</summary>
public static class Seeder
{
    // Documented development value, not a secret.
    private const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<User> users, DateOnly today)
    {
        if (await db.Users.AnyAsync())
            return;

        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        db.Boards.Add(WebsiteRelaunch(alice, bob, today));
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    private static Board WebsiteRelaunch(User alice, User bob, DateOnly today)
    {
        var board = new Board
        {
            Id = Guid.CreateVersion7(),
            Name = "Website relaunch",
            OwnerId = alice.Id,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        board.Members.Add(new() { UserId = alice.Id });
        board.Members.Add(new() { UserId = bob.Id });

        Label AddLabel(string name, LabelColor color)
        {
            var label = new Label { Id = Guid.CreateVersion7(), Name = name, Color = color, Position = board.Labels.Count };
            board.Labels.Add(label);
            return label;
        }

        var content = AddLabel("Content", LabelColor.Purple);
        var design = AddLabel("Design", LabelColor.Amber);
        var development = AddLabel("Development", LabelColor.Blue);
        var marketing = AddLabel("Marketing", LabelColor.Pink);
        var research = AddLabel("Research", LabelColor.Teal);

        BoardList AddList(string name)
        {
            var list = new BoardList { Id = Guid.CreateVersion7(), Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void AddCard(
            BoardList list, string title, Label[] labels, int? dueInDays = null, User[]? assigned = null,
            (string Text, bool Done)[]? checklist = null, string description = "")
        {
            var card = new Card
            {
                Id = Guid.CreateVersion7(),
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
                Position = list.Cards.Count,
            };
            card.Labels.AddRange(labels.Select((l, i) => new CardLabel { LabelId = l.Id, Position = i }));
            card.Assignees.AddRange((assigned ?? []).Select((u, i) => new CardAssignee { UserId = u.Id, Position = i }));
            card.Checklist.AddRange((checklist ?? []).Select((item, i) =>
                new ChecklistItem { Id = Guid.CreateVersion7(), Text = item.Text, Done = item.Done, Position = i }));
            list.Cards.Add(card);
        }

        // The first `done` items are ticked.
        static (string, bool)[] Items(int done, params string[] texts) =>
            [.. texts.Select((text, i) => (text, i < done))];

        var backlog = AddList("Backlog");
        var inProgress = AddList("In progress");
        var review = AddList("Review");
        var finished = AddList("Done");

        AddCard(backlog, "Write the redirect map", [content]);
        AddCard(backlog, "Choose an analytics tool", [research], dueInDays: 14, assigned: [bob]);
        AddCard(backlog, "Collect customer quotes", [content, marketing], checklist: Items(0,
            "Pick five customers", "Write the request", "Send the request", "Get approval to publish"));
        AddCard(inProgress, "Design the pricing page", [design], dueInDays: 2, assigned: [alice],
            checklist: Items(3,
                "Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                "Draw the tablet version", "Review with sales"),
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.");
        AddCard(inProgress, "Move the blog to the new CMS", [development, content], dueInDays: -1, assigned: [alice, bob],
            checklist: Items(6,
                "Export the old posts", "Set up categories", "Import the posts", "Move the images",
                "Fix internal links", "Add author pages", "Set up redirects", "Check the feed", "Switch the menu link"));
        AddCard(review, "Accessibility audit", [design, research], dueInDays: 1, assigned: [bob],
            checklist: Items(4, "Test with the keyboard", "Test with a screen reader", "Check the contrast", "Write up findings"));
        AddCard(review, "Contact form with spam filter", [development], assigned: [alice]);
        AddCard(finished, "Set up the staging environment", [development], assigned: [bob],
            checklist: Items(3, "Create the server", "Add the deploy script", "Protect it with a password"));

        return board;
    }

    private static async Task<User> CreateUserAsync(UserManager<User> users, string email, string name)
    {
        var user = new User { UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
