using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

/// <summary>Demo data for the Development environment, added only to an empty database.</summary>
public static class SeedData
{
    public const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users, TimeProvider time)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();

            if (await db.Users.AnyAsync())
            {
                return;
            }

            var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg", PersonColor.Green);
            var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind", PersonColor.Peach);
            await CreateUserAsync(users, "carol@example.test", "Carol Dahl", PersonColor.Lilac);

            db.Boards.Add(WebsiteRelaunch(alice, bob, time));
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        });
    }

    private static async Task<AppUser> CreateUserAsync(
        UserManager<AppUser> users, string email, string name, PersonColor color)
    {
        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = name,
            Color = color,
        };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(
                $"Could not seed {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
    }

    private static Board WebsiteRelaunch(AppUser alice, AppUser bob, TimeProvider time)
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var board = new Board { Name = "Website relaunch", CreatedAt = time.GetUtcNow() };
        board.Members.Add(new BoardMember { UserId = alice.Id, Role = BoardRole.Owner });
        board.Members.Add(new BoardMember { UserId = bob.Id, Role = BoardRole.Member });

        var labels = DefaultLabels.Create().ToDictionary(label => label.Name);
        board.Labels.AddRange(labels.Values);

        void List(string name, params Card[] cards)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            foreach (var card in cards)
            {
                card.Position = list.Cards.Count;
                list.Cards.Add(card);
            }

            board.Lists.Add(list);
        }

        Card Card(
            string title,
            string[] labelNames,
            int? dueInDays = null,
            (string Text, bool Done)[]? checklist = null,
            AppUser[]? assigned = null,
            string description = "")
        {
            var card = new Card
            {
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
            };
            card.Labels.AddRange(labelNames.Select((label, i) => new CardLabel { LabelId = labels[label].Id, Position = i }));
            card.Checklist.AddRange((checklist ?? []).Select((item, i) =>
                new ChecklistItem { Text = item.Text, IsDone = item.Done, Position = i }));
            card.Assignees.AddRange((assigned ?? []).Select(user => new CardAssignee { UserId = user.Id }));
            return card;
        }

        List(
            "Backlog",
            Card("Write the redirect map", ["Content"]),
            Card("Choose an analytics tool", ["Research"], dueInDays: 14, assigned: [bob]),
            Card(
                "Collect customer quotes",
                ["Content", "Marketing"],
                checklist:
                [
                    ("Pick five customers to ask", false),
                    ("Write the request", false),
                    ("Get written permission", false),
                    ("Choose photos", false),
                ]));

        List(
            "In progress",
            Card(
                "Design the pricing page",
                ["Design"],
                dueInDays: 2,
                checklist:
                [
                    ("Compare three layouts", true),
                    ("Agree on the plan names", true),
                    ("Draw the desktop version", true),
                    ("Draw the tablet version", false),
                    ("Review with sales", false),
                ],
                assigned: [alice],
                description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans."),
            Card(
                "Move the blog to the new CMS",
                ["Development", "Content"],
                dueInDays: -1,
                checklist:
                [
                    ("Export the old posts", true),
                    ("Set up the content types", true),
                    ("Import the posts", true),
                    ("Move the images", true),
                    ("Fix internal links", true),
                    ("Set up author pages", true),
                    ("Check the RSS feed", false),
                    ("Proofread the newest posts", false),
                    ("Switch over", false),
                ],
                assigned: [alice, bob]));

        List(
            "Review",
            Card(
                "Accessibility audit",
                ["Design", "Research"],
                dueInDays: 1,
                checklist:
                [
                    ("Check colour contrast", true),
                    ("Test with a keyboard only", true),
                    ("Test with a screen reader", true),
                    ("Write up the findings", true),
                ],
                assigned: [bob]),
            Card("Contact form with spam filter", ["Development"], assigned: [alice]));

        List(
            "Done",
            Card(
                "Set up the staging environment",
                ["Development"],
                checklist:
                [
                    ("Order the server", true),
                    ("Configure deployments", true),
                    ("Protect with a password", true),
                ],
                assigned: [bob]));

        return board;
    }
}
