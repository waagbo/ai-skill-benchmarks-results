using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Web.Data;

/// <summary>Development data, created once when the database has no users.</summary>
public static class Seeder
{
    public const string Password = "Passw0rd!";

    public static async Task SeedAsync(BoardDbContext db, UserManager<AppUser> users)
    {
        if (await db.Users.AnyAsync())
            return;

        // One transaction, so that an interrupted start does not leave half the data behind.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await CreateUser(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUser(users, "bob@example.test", "Bob Lind");
        await CreateUser(users, "carol@example.test", "Carol Dahl");

        var labels = DefaultLabels.Create();
        var board = new Board
        {
            Name = "Website relaunch",
            OwnerId = alice.Id,
            Members = [new() { UserId = alice.Id }, new() { UserId = bob.Id }],
            Labels = labels,
        };
        var today = DateOnly.FromDateTime(DateTime.Now);

        Card NewCard(string title, string[] labelNames, int? due = null, int done = 0, string[]? items = null,
            AppUser[]? assigned = null, string description = "") => new()
        {
            Title = title,
            Description = description,
            DueDate = due is { } days ? today.AddDays(days) : null,
            Labels = [.. labelNames.Select(n => labels.Single(l => l.Name == n))],
            Checklist = [.. (items ?? []).Select((text, i) => new ChecklistItem
                { Id = Guid.CreateVersion7(), Text = text, Done = i < done, Position = i })],
            Assignees = [.. (assigned ?? []).Select(u => new CardAssignee { UserId = u.Id })],
        };

        void AddList(string name, params Card[] cards)
        {
            for (var i = 0; i < cards.Length; i++)
                cards[i].Position = i;
            board.Lists.Add(new BoardList { Name = name, Position = board.Lists.Count, Cards = [.. cards] });
        }

        AddList("Backlog",
            NewCard("Write the redirect map", ["Content"]),
            NewCard("Choose an analytics tool", ["Research"], due: 14, assigned: [bob]),
            NewCard("Collect customer quotes", ["Content", "Marketing"],
                items: ["Pick five customers", "Send the request", "Edit the answers", "Get approval to publish"]));
        AddList("In progress",
            NewCard("Design the pricing page", ["Design"], due: 2, done: 3, assigned: [alice],
                items: ["Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                    "Draw the tablet version", "Review with sales"],
                description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans."),
            NewCard("Move the blog to the new CMS", ["Development", "Content"], due: -1, done: 6, assigned: [alice, bob],
                items: ["Export the old posts", "Map the categories", "Import a test batch", "Fix image links",
                    "Import all posts", "Set up authors", "Check the formatting", "Redirect old addresses", "Switch over"]));
        AddList("Review",
            NewCard("Accessibility audit", ["Design", "Research"], due: 1, done: 4, assigned: [bob],
                items: ["Check keyboard navigation", "Check colour contrast", "Test with a screen reader", "Write up findings"]),
            NewCard("Contact form with spam filter", ["Development"], assigned: [alice]));
        AddList("Done",
            NewCard("Set up the staging environment", ["Development"], done: 3, assigned: [bob],
                items: ["Create the server", "Configure deployment", "Add a test certificate"]));

        db.Boards.Add(board);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<AppUser> CreateUser(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, Name = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
