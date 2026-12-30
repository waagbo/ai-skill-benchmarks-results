using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

/// <summary>The development data from TASK.md, written only into an empty database.</summary>
public static class Seeder
{
    private const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users)
    {
        if (await db.Users.AnyAsync())
            return;

        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await AddUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await AddUserAsync(users, "bob@example.test", "Bob Lind");
        await AddUserAsync(users, "carol@example.test", "Carol Dahl");

        db.Boards.Add(WebsiteRelaunch(alice, bob, DateOnly.FromDateTime(DateTime.Now)));
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    private static Board WebsiteRelaunch(AppUser alice, AppUser bob, DateOnly today)
    {
        var board = NewBoard.Create("Website relaunch", alice.Id);
        board.Members.Add(new BoardMember { UserId = bob.Id });

        BoardList List(string name)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void Card(
            BoardList list, string title, string[] labels, AppUser[]? assignees = null, int? dueInDays = null,
            (string Text, bool Done)[]? checklist = null, string description = "")
        {
            var card = new Card
            {
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
                Position = list.Cards.Count,
            };
            card.Labels.AddRange(labels.Select((name, position) =>
                new CardLabel { Label = board.Labels.Single(l => l.Name == name), Position = position }));
            card.Assignees.AddRange(assignees ?? []);
            card.Checklist.AddRange((checklist ?? []).Select((item, position) =>
                new ChecklistItem { Text = item.Text, Done = item.Done, Position = position }));
            list.Cards.Add(card);
        }

        // The first `done` items are ticked.
        static (string, bool)[] Items(int done, params string[] texts) =>
            [.. texts.Select((text, index) => (text, index < done))];

        var backlog = List("Backlog");
        var inProgress = List("In progress");
        var review = List("Review");
        var finished = List("Done");

        Card(backlog, "Write the redirect map", ["Content"]);
        Card(backlog, "Choose an analytics tool", ["Research"], [bob], 14);
        Card(backlog, "Collect customer quotes", ["Content", "Marketing"], checklist: Items(0,
            "Pick the customers", "Send the request", "Collect the answers", "Get permission to publish"));
        Card(inProgress, "Design the pricing page", ["Design"], [alice], 2, Items(3,
                "Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                "Draw the tablet version", "Review with sales"),
            "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.");
        Card(inProgress, "Move the blog to the new CMS", ["Development", "Content"], [alice, bob], -1, Items(6,
            "Export the posts", "Export the images", "Set up the content types", "Import the posts",
            "Import the images", "Check the links", "Add the redirects", "Review with the editors", "Switch over"));
        Card(review, "Accessibility audit", ["Design", "Research"], [bob], 1, Items(4,
            "Walk through with the keyboard", "Check with a screen reader", "Check the contrast", "Write up the findings"));
        Card(review, "Contact form with spam filter", ["Development"], [alice]);
        Card(finished, "Set up the staging environment", ["Development"], [bob], checklist: Items(3,
            "Create the server", "Set up the database", "Add automatic deployment"));

        return board;
    }

    private static async Task<AppUser> AddUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, Name = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
