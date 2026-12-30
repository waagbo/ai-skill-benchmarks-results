using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

/// <summary>The development data of TASK.md. It is written once, into an empty database.</summary>
public static class Seed
{
    private const string Password = "Passw0rd!";

    public static async Task RunAsync(IServiceProvider services, DateOnly today)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var users = services.GetRequiredService<UserManager<User>>();
        if (await db.Users.AnyAsync())
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await AddUser(users, "alice@example.test", "Alice Berg");
        var bob = await AddUser(users, "bob@example.test", "Bob Lind");
        await AddUser(users, "carol@example.test", "Carol Dahl");

        var content = new Label { Name = "Content", Color = LabelColor.Purple };
        var design = new Label { Name = "Design", Color = LabelColor.Amber };
        var development = new Label { Name = "Development", Color = LabelColor.Blue };
        var marketing = new Label { Name = "Marketing", Color = LabelColor.Pink };
        var research = new Label { Name = "Research", Color = LabelColor.Teal };

        BoardList List(string name, params Card[] cards)
        {
            for (var i = 0; i < cards.Length; i++)
            {
                cards[i].Position = i;
            }

            return new BoardList { Name = name, Cards = [.. cards] };
        }

        Card Card(string title, Label[] labels, int? due = null, User[]? assignees = null,
            (string Text, bool Done)[]? checklist = null, string description = "") => new()
            {
                Title = title,
                Description = description,
                DueDate = due is { } days ? today.AddDays(days) : null,
                Labels = [.. labels],
                Assignees = [.. assignees ?? []],
                Checklist = [.. (checklist ?? []).Select((c, i) => new ChecklistItem { Text = c.Text, Done = c.Done, Position = i })],
            };

        List<BoardList> lists =
        [
            List("Backlog",
                Card("Write the redirect map", [content]),
                Card("Choose an analytics tool", [research], due: 14, assignees: [bob]),
                Card("Collect customer quotes", [content, marketing], checklist:
                [
                    ("Pick five customers", false), ("Write the questions", false),
                    ("Hold the interviews", false), ("Get approval to publish", false),
                ])),
            List("In progress",
                Card("Design the pricing page", [design], due: 2, assignees: [alice],
                    description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
                    checklist:
                    [
                        ("Compare three layouts", true), ("Agree on the plan names", true),
                        ("Draw the desktop version", true), ("Draw the tablet version", false),
                        ("Review with sales", false),
                    ]),
                Card("Move the blog to the new CMS", [development, content], due: -1, assignees: [alice, bob], checklist:
                [
                    ("Export the old posts", true), ("Set up the content types", true), ("Import the posts", true),
                    ("Move the images", true), ("Check the internal links", true), ("Rebuild the templates", true),
                    ("Add redirects", false), ("Train the editors", false), ("Switch off the old blog", false),
                ])),
            List("Review",
                Card("Accessibility audit", [design, research], due: 1, assignees: [bob], checklist:
                [
                    ("Keyboard walkthrough", true), ("Screen reader test", true),
                    ("Contrast check", true), ("Write up the findings", true),
                ]),
                Card("Contact form with spam filter", [development], assignees: [alice])),
            List("Done",
                Card("Set up the staging environment", [development], assignees: [bob], checklist:
                [
                    ("Create the server", true), ("Configure deployment", true), ("Add monitoring", true),
                ])),
        ];
        for (var i = 0; i < lists.Count; i++)
        {
            lists[i].Position = i;
        }

        db.Boards.Add(new Board
        {
            Name = "Website relaunch",
            OwnerId = alice.Id,
            CreatedAt = DateTimeOffset.UtcNow,
            Members = [new BoardMember { UserId = alice.Id }, new BoardMember { UserId = bob.Id }],
            Labels = [content, design, development, marketing, research],
            Lists = lists,
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<User> AddUser(UserManager<User> users, string email, string name)
    {
        var user = new User { UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
