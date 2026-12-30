using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data;

/// <summary>
/// Brings the development database up to date and fills it, when it is empty, with the data of TASK.md.
/// Never runs outside Development: the password below is public.
/// </summary>
public static class DevelopmentSeed
{
    private const string Password = "Passw0rd!";

    public static async Task MigrateAndSeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        await db.Database.MigrateAsync();

        // One transaction: a start that fails half way leaves the database empty, to be seeded next time.
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        db.Boards.Add(WebsiteRelaunch(alice, bob, today: DateOnly.FromDateTime(DateTime.Today)));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    /// <summary>The board of TASK.md. The texts that TASK.md does not give are those of reference/card.png.</summary>
    private static Board WebsiteRelaunch(AppUser alice, AppUser bob, DateOnly today)
    {
        var board = new Board { Name = "Website relaunch" };
        board.Members.Add(new BoardMember { User = alice, Role = BoardRole.Owner });
        board.Members.Add(new BoardMember { User = bob, Role = BoardRole.Member });
        board.Labels.AddRange(Label.ForNewBoard());

        AddList("Backlog",
            NewCard("Write the redirect map", ["Content"]),
            NewCard("Choose an analytics tool", ["Research"], due: 14, assigned: [bob]),
            NewCard("Collect customer quotes", ["Content", "Marketing"], done: 0, items:
                ["Pick five customers", "Write the questions", "Send the requests", "Get permission to quote"]));
        AddList("In progress",
            NewCard("Design the pricing page", ["Design"], due: 2, assigned: [alice], done: 3, items:
                [
                    "Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                    "Draw the tablet version", "Review with sales",
                ],
                description: "Show the three plans side by side, with the yearly price first.\n"
                    + "The comparison table goes below the plans."),
            NewCard("Move the blog to the new CMS", ["Development", "Content"], due: -1, assigned: [alice, bob],
                done: 6, items:
                [
                    "Export the old posts", "Set up the content types", "Write the import script",
                    "Import a test batch", "Move the images", "Check the author pages",
                    "Redirect the old addresses", "Train the writers", "Switch over the feed",
                ]));
        AddList("Review",
            NewCard("Accessibility audit", ["Design", "Research"], due: 1, assigned: [bob], done: 4, items:
                ["Check keyboard use", "Check colour contrast", "Test with a screen reader", "Write up the findings"]),
            NewCard("Contact form with spam filter", ["Development"], assigned: [alice]));
        AddList("Done",
            NewCard("Set up the staging environment", ["Development"], assigned: [bob], done: 3, items:
                ["Create the server", "Copy the content", "Protect it with a password"]));

        return board;

        void AddList(string name, params Card[] cards)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            foreach (var card in cards)
            {
                card.Position = list.Cards.Count;
                list.Cards.Add(card);
            }

            board.Lists.Add(list);
        }

        // due: days from the day of seeding. done: how many of the items, from the first, are ticked.
        Card NewCard(
            string title, string[] labels, int? due = null, AppUser[]? assigned = null,
            string[]? items = null, int done = 0, string description = "")
        {
            var card = new Card
            {
                Title = title,
                Description = description,
                DueDate = due is { } days ? today.AddDays(days) : null,
            };
            card.Labels.AddRange(labels.Select((label, position) =>
                new CardLabel { Label = board.Labels.Single(l => l.Name == label), Position = position }));
            card.Assignees.AddRange((assigned ?? []).Select(user => new CardAssignee { User = user }));
            card.Checklist.AddRange((items ?? []).Select((text, position) =>
                new ChecklistItem { Text = text, Position = position, Done = position < done }));
            return card;
        }
    }

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(
                $"Could not seed {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
    }
}
