using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

/// <summary>Demo data for the Development environment. Runs only against an empty database.</summary>
public static class Seeder
{
    public const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users, DateOnly today)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        // One transaction, so that a start that is interrupted leaves an empty database behind.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        var board = BoardFactory.Create("Website relaunch", alice.Id);
        board.Members.Add(new BoardMember { UserId = bob.Id, Role = BoardRole.Member });

        var labels = board.Labels.ToDictionary(l => l.Name);

        var backlog = AddList("Backlog");
        var inProgress = AddList("In progress");
        var review = AddList("Review");
        var done = AddList("Done");

        AddCard(backlog, "Write the redirect map", ["Content"]);
        AddCard(backlog, "Choose an analytics tool", ["Research"], dueInDays: 14, assignees: [bob]);
        AddCard(backlog, "Collect customer quotes", ["Content", "Marketing"], checklist:
        [
            "Pick the customers to ask", "Write the request", "Send the request", "Edit the quotes",
        ]);

        AddCard(inProgress, "Design the pricing page", ["Design"], dueInDays: 2, assignees: [alice], done: 3,
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
            checklist:
            [
                "Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                "Draw the tablet version", "Review with sales",
            ]);
        AddCard(inProgress, "Move the blog to the new CMS", ["Development", "Content"], dueInDays: -1,
            assignees: [alice, bob], done: 6, checklist:
            [
                "Export the old posts", "Set up the content types", "Import the posts", "Move the images",
                "Keep the post addresses", "Rebuild the categories", "Check the code samples",
                "Add the redirects", "Switch the feed",
            ]);

        AddCard(review, "Accessibility audit", ["Design", "Research"], dueInDays: 1, assignees: [bob], done: 4,
            checklist:
            [
                "Keyboard navigation", "Colour contrast", "Screen reader pass", "Write up the findings",
            ]);
        AddCard(review, "Contact form with spam filter", ["Development"], assignees: [alice]);

        AddCard(done, "Set up the staging environment", ["Development"], assignees: [bob], done: 3, checklist:
        [
            "Create the server", "Configure the deployment", "Protect it with a password",
        ]);

        db.Boards.Add(board);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        BoardList AddList(string name)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void AddCard(
            BoardList list,
            string title,
            string[] labelNames,
            int? dueInDays = null,
            AppUser[]? assignees = null,
            string[]? checklist = null,
            int done = 0,
            string description = "")
        {
            list.Cards.Add(new Card
            {
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
                Position = list.Cards.Count,
                Labels = [.. labelNames.Select((n, i) => new CardLabel { Label = labels[n], Position = i })],
                Assignees = [.. (assignees ?? []).Select(u => new CardAssignee { UserId = u.Id })],
                Checklist = [.. (checklist ?? []).Select((text, i) => new ChecklistItem { Text = text, Position = i, Done = i < done })],
            });
        }
    }

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, Name = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(
                $"Could not seed {email}: {string.Join(' ', result.Errors.Select(e => e.Description))}");
    }
}
