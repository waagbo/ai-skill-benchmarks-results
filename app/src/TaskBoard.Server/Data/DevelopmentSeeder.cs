using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

/// <summary>Fills an empty database with the demo data described in TASK.md.</summary>
public class DevelopmentSeeder(AppDbContext db, UserManager<AppUser> users, TimeProvider time)
{
    private const string Password = "Passw0rd!";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken) || await db.Boards.AnyAsync(cancellationToken))
        {
            return;
        }

        // One transaction, so an interrupted start never leaves half the data behind.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var alice = await CreateUserAsync("alice@example.test", "Alice Berg", "green");
        var bob = await CreateUserAsync("bob@example.test", "Bob Lind", "orange");
        await CreateUserAsync("carol@example.test", "Carol Dahl", "purple");

        var now = time.GetUtcNow();
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var boardId = Guid.CreateVersion7();
        var board = new Board
        {
            Id = boardId,
            Name = "Website relaunch",
            CreatedAt = now,
            Labels = DefaultLabels.For(boardId),
            Members =
            [
                new() { UserId = alice.Id, IsOwner = true, AddedAt = now },
                new() { UserId = bob.Id, AddedAt = now.AddSeconds(1) },
            ],
        };

        BoardList List(string name, params Card[] cards)
        {
            var list = new BoardList
            {
                Id = Guid.CreateVersion7(),
                Name = name,
                Position = board.Lists.Count,
                Cards = [.. cards],
            };
            for (var i = 0; i < cards.Length; i++)
            {
                cards[i].Position = i;
            }

            board.Lists.Add(list);
            return list;
        }

        Card Card(
            string title,
            string[] labels,
            int? dueInDays = null,
            AppUser[]? assignees = null,
            (string Text, bool Done)[]? checklist = null,
            string description = "") => new()
        {
            Id = Guid.CreateVersion7(),
            Title = title,
            Description = description,
            DueDate = dueInDays is { } days ? today.AddDays(days) : null,
            Labels = [.. labels.Select((name, position) => new CardLabel { LabelId = board.Labels.Single(l => l.Name == name).Id, Position = position })],
            Assignees = [.. (assignees ?? []).Select((user, position) => new CardAssignee { UserId = user.Id, Position = position })],
            Checklist = [.. (checklist ?? []).Select((item, position) => new ChecklistItem
            {
                Id = Guid.CreateVersion7(),
                Text = item.Text,
                IsDone = item.Done,
                Position = position,
            })],
        };

        List("Backlog",
            Card("Write the redirect map", ["Content"]),
            Card("Choose an analytics tool", ["Research"], dueInDays: 14, assignees: [bob]),
            Card("Collect customer quotes", ["Content", "Marketing"], checklist:
            [
                ("Pick five customers to ask", false),
                ("Send the request", false),
                ("Follow up after a week", false),
                ("Get permission to publish", false),
            ]));

        List("In progress",
            Card("Design the pricing page", ["Design"], dueInDays: 2, assignees: [alice],
                description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
                checklist:
                [
                    ("Compare three layouts", true),
                    ("Agree on the plan names", true),
                    ("Draw the desktop version", true),
                    ("Draw the tablet version", false),
                    ("Review with sales", false),
                ]),
            Card("Move the blog to the new CMS", ["Development", "Content"], dueInDays: -1, assignees: [alice, bob], checklist:
            [
                ("Export the old posts", true),
                ("Set up the content types", true),
                ("Import the posts", true),
                ("Move the images", true),
                ("Recreate the categories", true),
                ("Set up the author pages", true),
                ("Check the internal links", false),
                ("Redirect the old addresses", false),
                ("Switch off the old blog", false),
            ]));

        List("Review",
            Card("Accessibility audit", ["Design", "Research"], dueInDays: 1, assignees: [bob], checklist:
            [
                ("Check keyboard navigation", true),
                ("Check colour contrast", true),
                ("Test with a screen reader", true),
                ("Write up the findings", true),
            ]),
            Card("Contact form with spam filter", ["Development"], assignees: [alice]));

        List("Done",
            Card("Set up the staging environment", ["Development"], assignees: [bob], checklist:
            [
                ("Create the server", true),
                ("Set up deployment", true),
                ("Add a password", true),
            ]));

        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<AppUser> CreateUserAsync(string email, string name, string avatarColor)
    {
        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = name,
            AvatarColor = avatarColor,
        };

        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(
                $"Could not seed {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
    }
}
