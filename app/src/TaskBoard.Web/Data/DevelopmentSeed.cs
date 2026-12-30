using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

/// <summary>The data listed in TASK.md. The password is published there; this never runs outside Development.</summary>
internal static class DevelopmentSeed
{
    private const string Password = "Passw0rd!";

    public static async Task SeedAsync(BoardDbContext db, UserManager<AppUser> users, TimeProvider clock, CancellationToken ct)
    {
        // All or nothing: a half-seeded database would never be seeded again.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

        var board = new Board { Id = Guid.CreateVersion7(), Name = "Website relaunch", OwnerId = alice.Id, CreatedAt = now };
        board.Members.Add(new BoardMember { UserId = alice.Id, AddedAt = now });
        board.Members.Add(new BoardMember { UserId = bob.Id, AddedAt = now });

        var labels = DefaultLabels.Create();
        board.Labels.AddRange(labels);
        db.Boards.Add(board);

        var backlog = AddList("Backlog");
        var inProgress = AddList("In progress");
        var review = AddList("Review");
        var done = AddList("Done");

        AddCard(backlog, "Write the redirect map", ["Content"]);
        AddCard(backlog, "Choose an analytics tool", ["Research"], dueInDays: 14, assignees: [bob]);
        AddCard(backlog, "Collect customer quotes", ["Content", "Marketing"], done: 0, items:
            ["Pick five customers", "Write the request email", "Collect the replies", "Get permission to publish"]);

        AddCard(inProgress, "Design the pricing page", ["Design"], dueInDays: 2, assignees: [alice], done: 3, items:
            ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"],
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.");
        AddCard(inProgress, "Move the blog to the new CMS", ["Development", "Content"], dueInDays: -1, assignees: [alice, bob], done: 6, items:
            [
                "Export the old posts", "Set up the content types", "Import the posts", "Move the images",
                "Check the author pages", "Update internal links", "Redirect the old addresses",
                "Proofread the latest posts", "Switch the feed over",
            ]);

        AddCard(review, "Accessibility audit", ["Design", "Research"], dueInDays: 1, assignees: [bob], done: 4, items:
            ["Test with a keyboard", "Test with a screen reader", "Check the contrast", "Write up the findings"]);
        AddCard(review, "Contact form with spam filter", ["Development"], assignees: [alice]);

        AddCard(done, "Set up the staging environment", ["Development"], assignees: [bob], done: 3, items:
            ["Order the server", "Set up the deployment", "Protect it with a password"]);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        BoardList AddList(string name)
        {
            var list = new BoardList { Id = Guid.CreateVersion7(), Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void AddCard(
            BoardList list, string title, string[] labelNames, int? dueInDays = null,
            AppUser[]? assignees = null, int done = 0, string[]? items = null, string description = "")
        {
            var card = new Card
            {
                Id = Guid.CreateVersion7(),
                BoardId = board.Id,
                ListId = list.Id,
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
                Position = db.Cards.Local.Count(c => c.ListId == list.Id),
            };
            card.Labels.AddRange(labelNames.Select((name, position) =>
                new CardLabel { LabelId = labels.Single(l => l.Name == name).Id, Position = position }));
            card.Assignees.AddRange((assignees ?? []).Select((user, position) =>
                new CardAssignee { UserId = user.Id, Position = position }));
            card.Checklist.AddRange((items ?? []).Select((text, position) =>
                new ChecklistItem { Id = Guid.CreateVersion7(), Text = text, IsDone = position < done, Position = position }));
            db.Cards.Add(card);
        }
    }

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { Id = Guid.CreateVersion7(), UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException($"Seeding {email} failed: {string.Join(", ", result.Errors.Select(e => e.Code))}");
    }
}
