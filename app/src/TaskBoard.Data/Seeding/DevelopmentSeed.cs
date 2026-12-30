using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Data.Seeding;

/// <summary>The data of the "Seed data" section in TASK.md.</summary>
public static class DevelopmentSeed
{
    private const string Password = "Passw0rd!";

    /// <summary>Seeds the database if it has no users.</summary>
    /// <param name="db">The migrated database.</param>
    /// <param name="today">The day of seeding, which the due dates are relative to.</param>
    public static async Task SeedAsync(TaskBoardDbContext db, DateOnly today)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var alice = CreateUser("alice@example.test", "Alice Berg");
        var bob = CreateUser("bob@example.test", "Bob Lind");
        var carol = CreateUser("carol@example.test", "Carol Dahl");
        db.Users.AddRange(alice, bob, carol);

        // One SaveChanges, so the database is seeded completely or not at all.
        db.Boards.Add(CreateWebsiteRelaunch(today, alice, bob));
        await db.SaveChangesAsync();
    }

    private static User CreateUser(string email, string displayName)
    {
        var normalizer = new UpperInvariantLookupNormalizer();
        var user = new User
        {
            DisplayName = displayName,
            UserName = email,
            NormalizedUserName = normalizer.NormalizeName(email),
            Email = email,
            NormalizedEmail = normalizer.NormalizeEmail(email),
            EmailConfirmed = true,
            LockoutEnabled = true,
            SecurityStamp = Guid.NewGuid().ToString(),
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
        return user;
    }

    private static Board CreateWebsiteRelaunch(DateOnly today, User alice, User bob)
    {
        var board = new Board { Name = "Website relaunch" };

        var owner = new BoardMember { User = alice, Role = BoardRole.Owner };
        var member = new BoardMember { User = bob, Role = BoardRole.Member };
        board.Members.AddRange([owner, member]);

        board.Labels.AddRange(Label.CreateDefaults());
        Label LabelNamed(string name) => board.Labels.Single(label => label.Name == name);

        BoardList AddList(string name)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void AddCard(
            BoardList list,
            string title,
            string[] labels,
            int? dueInDays = null,
            string[]? done = null,
            string[]? open = null,
            BoardMember[]? assignees = null,
            string description = "")
        {
            var card = new Card
            {
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
                Position = list.Cards.Count,
            };
            card.Labels.AddRange(labels.Select((name, index) => new CardLabel { Label = LabelNamed(name), Position = index }));
            card.Assignees.AddRange((assignees ?? []).Select(assignee => new CardAssignee { Member = assignee }));

            var items = (done ?? []).Select(text => (Text: text, IsDone: true))
                .Concat((open ?? []).Select(text => (Text: text, IsDone: false)));
            card.Checklist.AddRange(items.Select((item, index) =>
                new ChecklistItem { Text = item.Text, IsDone = item.IsDone, Position = index }));

            list.Cards.Add(card);
        }

        var backlog = AddList("Backlog");
        var inProgress = AddList("In progress");
        var review = AddList("Review");
        var finished = AddList("Done");

        // TASK.md gives the checklist counts only. The item texts of the pricing page are those in
        // reference/card.png, as is its description. The other item texts are made up.
        AddCard(backlog, "Write the redirect map", ["Content"]);
        AddCard(backlog, "Choose an analytics tool", ["Research"], dueInDays: 14, assignees: [member]);
        AddCard(backlog, "Collect customer quotes", ["Content", "Marketing"],
            open: ["Pick the customers to ask", "Write the request", "Send the requests", "Get permission to publish"]);

        AddCard(inProgress, "Design the pricing page", ["Design"], dueInDays: 2,
            done: ["Compare three layouts", "Agree on the plan names", "Draw the desktop version"],
            open: ["Draw the tablet version", "Review with sales"],
            assignees: [owner],
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.");
        AddCard(inProgress, "Move the blog to the new CMS", ["Development", "Content"], dueInDays: -1,
            done:
            [
                "Export the old posts", "Set up the content types", "Move the images",
                "Import the posts", "Move the author pages", "Set up the categories",
            ],
            open: ["Fix the internal links", "Test the RSS feed", "Switch over the address"],
            assignees: [owner, member]);

        AddCard(review, "Accessibility audit", ["Design", "Research"], dueInDays: 1,
            done: ["Check keyboard navigation", "Check colour contrast", "Test with a screen reader", "Write up the findings"],
            assignees: [member]);
        AddCard(review, "Contact form with spam filter", ["Development"], assignees: [owner]);

        AddCard(finished, "Set up the staging environment", ["Development"],
            done: ["Create the server", "Set up the deployment", "Protect it with a password"],
            assignees: [member]);

        return board;
    }
}
