using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

/// <summary>
/// The demonstration data of TASK.md. The password is public, so this must only ever run in Development.
/// </summary>
public static class DevelopmentSeeder
{
    private const string Password = "Passw0rd!";

    public static async Task MigrateAndSeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            if (await db.Users.AnyAsync())
            {
                return;
            }

            // One transaction, so a failure does not leave a half filled database that is never filled again.
            await using var transaction = await db.Database.BeginTransactionAsync();
            await SeedAsync(db, users);
            await transaction.CommitAsync();
        });
    }

    private static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users)
    {
        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        var board = new Board { Id = Guid.CreateVersion7(), Name = "Website relaunch", CreatedAt = DateTimeOffset.UtcNow };
        board.Members.Add(new BoardMember { UserId = alice.Id, Role = BoardRole.Owner });
        board.Members.Add(new BoardMember { UserId = bob.Id, Role = BoardRole.Member });

        Label AddLabel(string name, LabelColour colour)
        {
            var label = new Label { Id = Guid.CreateVersion7(), Colour = colour };
            label.Rename(name);
            board.Labels.Add(label);
            return label;
        }

        var content = AddLabel("Content", LabelColour.Purple);
        var design = AddLabel("Design", LabelColour.Orange);
        var development = AddLabel("Development", LabelColour.Blue);
        var marketing = AddLabel("Marketing", LabelColour.Pink);
        var research = AddLabel("Research", LabelColour.Teal);

        BoardList AddList(string name)
        {
            var list = new BoardList { Id = Guid.CreateVersion7(), Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        var backlog = AddList("Backlog");
        var inProgress = AddList("In progress");
        var review = AddList("Review");
        var done = AddList("Done");

        var today = DateOnly.FromDateTime(DateTime.Now);

        void AddCard(
            BoardList list,
            string title,
            Label[] labels,
            int? dueInDays = null,
            string[]? checklist = null,
            int checked_ = 0,
            AppUser[]? assignees = null,
            string description = "")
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
            card.Assignees.AddRange((assignees ?? []).Select(u => new CardAssignee { UserId = u.Id }));
            card.Checklist.AddRange((checklist ?? []).Select((text, i) => new ChecklistItem
            {
                Id = Guid.CreateVersion7(),
                Text = text,
                IsDone = i < checked_,
                Position = i,
            }));
            list.Cards.Add(card);
        }

        AddCard(backlog, "Write the redirect map", [content]);
        AddCard(backlog, "Choose an analytics tool", [research], dueInDays: 14, assignees: [bob]);
        AddCard(backlog, "Collect customer quotes", [content, marketing],
            checklist: ["List the customers to ask", "Write the request", "Collect the answers", "Get permission to publish"]);
        AddCard(inProgress, "Design the pricing page", [design], dueInDays: 2,
            checklist: ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"],
            checked_: 3,
            assignees: [alice],
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.");
        AddCard(inProgress, "Move the blog to the new CMS", [development, content], dueInDays: -1,
            checklist: ["Export the old posts", "Set up the content types", "Import the posts", "Move the images", "Check the links",
                "Set up the redirects", "Train the writers", "Switch the domain", "Archive the old blog"],
            checked_: 6,
            assignees: [alice, bob]);
        AddCard(review, "Accessibility audit", [design, research], dueInDays: 1,
            checklist: ["Test with a keyboard", "Test with a screen reader", "Check the colour contrast", "Write the report"],
            checked_: 4,
            assignees: [bob]);
        AddCard(review, "Contact form with spam filter", [development], assignees: [alice]);
        AddCard(done, "Set up the staging environment", [development],
            checklist: ["Create the server", "Set up the database", "Protect it with a password"],
            checked_: 3,
            assignees: [bob]);

        db.Boards.Add(board);
        await db.SaveChangesAsync();
    }

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { Id = Guid.CreateVersion7(), UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException($"Seeding {email} failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");
    }
}
