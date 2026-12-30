using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Data.Seed;

/// <summary>The data in TASK.md. Only for development, and only into an empty database.</summary>
public static class DevelopmentSeed
{
    private const string Password = "Passw0rd!";

    public static async Task SeedAsync(
        BoardDbContext db, UserManager<AppUser> users, TimeProvider time, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        // One transaction, so that an interrupted start cannot leave half the data behind.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        db.Boards.Add(WebsiteRelaunch(alice, bob, time));
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static Board WebsiteRelaunch(AppUser alice, AppUser bob, TimeProvider time)
    {
        // Due dates are relative to the day of seeding.
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var board = new Board { Name = "Website relaunch", CreatedAt = time.GetUtcNow() };
        board.Members.Add(new BoardMember { UserId = alice.Id, Role = BoardRole.Owner });
        board.Members.Add(new BoardMember { UserId = bob.Id, Role = BoardRole.Member });
        board.Labels.AddRange(DefaultLabels.Create());
        var labels = board.Labels.ToDictionary(l => l.Name);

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

        Card NewCard(
            string title,
            string[] cardLabels,
            int? dueInDays = null,
            string[]? done = null,
            string[]? open = null,
            AppUser[]? assignees = null,
            string description = "")
        {
            var card = new Card
            {
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
            };

            foreach (var name in cardLabels)
            {
                card.Labels.Add(new CardLabel { LabelId = labels[name].Id, Position = card.Labels.Count });
            }

            foreach (var (text, isDone) in (done ?? []).Select(t => (t, true)).Concat((open ?? []).Select(t => (t, false))))
            {
                card.Checklist.Add(new ChecklistItem { Text = text, Done = isDone, Position = card.Checklist.Count });
            }

            foreach (var person in assignees ?? [])
            {
                card.Assignees.Add(new CardAssignee { UserId = person.Id, Position = card.Assignees.Count });
            }

            return card;
        }

        AddList("Backlog",
            NewCard("Write the redirect map", ["Content"]),
            NewCard("Choose an analytics tool", ["Research"], dueInDays: 14, assignees: [bob]),
            NewCard("Collect customer quotes", ["Content", "Marketing"], open:
            [
                "Pick five customers to ask", "Write the request email",
                "Collect the replies", "Get permission to publish",
            ]));

        AddList("In progress",
            NewCard("Design the pricing page", ["Design"], dueInDays: 2,
                done: ["Compare three layouts", "Agree on the plan names", "Draw the desktop version"],
                open: ["Draw the tablet version", "Review with sales"],
                assignees: [alice],
                description: "Show the three plans side by side, with the yearly price first.\n"
                    + "The comparison table goes below the plans."),
            NewCard("Move the blog to the new CMS", ["Development", "Content"], dueInDays: -1,
                done:
                [
                    "Export the old posts", "Set up the content model", "Import the posts",
                    "Move the images", "Check internal links", "Rebuild the category pages",
                ],
                open: ["Set up redirects", "Proofread the migrated posts", "Switch off the old blog"],
                assignees: [alice, bob]));

        AddList("Review",
            NewCard("Accessibility audit", ["Design", "Research"], dueInDays: 1,
                done:
                [
                    "Run the automated checks", "Test with the keyboard only",
                    "Test with a screen reader", "Check the colour contrast",
                ],
                assignees: [bob]),
            NewCard("Contact form with spam filter", ["Development"], assignees: [alice]));

        AddList("Done",
            NewCard("Set up the staging environment", ["Development"],
                done: ["Create the server", "Set up the deployment", "Add the test data"],
                assignees: [bob]));

        return board;
    }

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(
                $"Seeding {email} failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");
    }
}
