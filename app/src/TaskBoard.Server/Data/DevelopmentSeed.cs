using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

/// <summary>The seed data of TASK.md. Only for <c>Development</c>, and only into an empty database.</summary>
public static class DevelopmentSeed
{
    private const string Password = "Passw0rd!";

    public static async Task RunAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var users = services.GetRequiredService<UserManager<User>>();
        // All or nothing: a half-seeded database would never be completed.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        SeedBoard(db, alice, bob);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static void SeedBoard(AppDbContext db, User alice, User bob)
    {
        var board = new Board { Name = "Website relaunch", OwnerId = alice.Id };
        board.Memberships.Add(new Membership { UserId = alice.Id });
        board.Memberships.Add(new Membership { UserId = bob.Id });

        var labels = ReferenceLabels.Create();
        var (content, design, development, marketing, research) = (labels[0], labels[1], labels[2], labels[3], labels[4]);
        board.Labels.AddRange(labels);
        // Adding the board gives the labels the ids that the cards refer to.
        db.Boards.Add(board);

        var today = DateOnly.FromDateTime(DateTime.Now);

        AddList("Backlog",
            NewCard("Write the redirect map", [content]),
            NewCard("Choose an analytics tool", [research], dueInDays: 14, assignees: [bob]),
            NewCard("Collect customer quotes", [content, marketing], checklist: Items(0,
                "List customers to ask", "Draft the request", "Send the requests", "Pick the best quotes")));
        AddList("In progress",
            NewCard("Design the pricing page", [design], dueInDays: 2, assignees: [alice],
                description: "Show the three plans side by side, with the yearly price first.\n"
                    + "The comparison table goes below the plans.",
                checklist: Items(3,
                    "Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                    "Draw the tablet version", "Review with sales")),
            NewCard("Move the blog to the new CMS", [development, content], dueInDays: -1, assignees: [alice, bob],
                checklist: Items(6,
                    "Export the old posts", "Set up the content types", "Import the posts", "Move the images",
                    "Rebuild the categories", "Check the author pages", "Redirect the old addresses",
                    "Proofread the newest posts", "Switch over")));
        AddList("Review",
            NewCard("Accessibility audit", [design, research], dueInDays: 1, assignees: [bob], checklist: Items(4,
                "Check the colour contrast", "Try keyboard navigation", "Test with a screen reader",
                "Write up the findings")),
            NewCard("Contact form with spam filter", [development], assignees: [alice]));
        AddList("Done",
            NewCard("Set up the staging environment", [development], assignees: [bob], checklist: Items(3,
                "Create the server", "Deploy the current site", "Protect it with a password")));

        void AddList(string name, params Card[] cards)
        {
            for (var position = 0; position < cards.Length; position++)
            {
                cards[position].Position = position;
            }

            var list = new CardList { Name = name, Position = board.Lists.Count };
            list.Cards.AddRange(cards);
            board.Lists.Add(list);
        }

        Card NewCard(
            string title, Label[] labels, int? dueInDays = null, User[]? assignees = null,
            string description = "", ChecklistItem[]? checklist = null)
        {
            var card = new Card
            {
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
            };
            card.Labels.AddRange(labels.Select((label, position) => new CardLabel { LabelId = label.Id, Position = position }));
            card.Assignees.AddRange((assignees ?? []).Select(user => new CardAssignee { UserId = user.Id }));
            card.ChecklistItems.AddRange(checklist ?? []);
            return card;
        }

        static ChecklistItem[] Items(int ticked, params string[] texts) =>
            [.. texts.Select((text, position) => new ChecklistItem { Text = text, IsTicked = position < ticked, Position = position })];
    }

    private static async Task<User> CreateUserAsync(UserManager<User> users, string email, string displayName)
    {
        var user = new User { UserName = email, Email = email, DisplayName = displayName };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(
                $"Could not seed {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
    }
}
