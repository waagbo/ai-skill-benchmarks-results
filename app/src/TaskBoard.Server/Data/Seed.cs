using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

/// <summary>The development data of TASK.md.</summary>
public static class Seed
{
    public static List<Label> DefaultLabels() =>
    [
        new() { Name = "Content", Colour = LabelColour.Purple },
        new() { Name = "Design", Colour = LabelColour.Amber },
        new() { Name = "Development", Colour = LabelColour.Blue },
        new() { Name = "Marketing", Colour = LabelColour.Pink },
        new() { Name = "Research", Colour = LabelColour.Teal },
    ];

    public static async Task Run(BoardDb db, UserManager<AppUser> users)
    {
        if (await db.Users.AnyAsync()) return;

        // One transaction, so a failure half way leaves an empty database that is seeded next time.
        await using var transaction = await db.Database.BeginTransactionAsync();

        async Task<AppUser> User(string name, string email)
        {
            var user = new AppUser { Name = name, Email = email, UserName = email };
            var result = await users.CreateAsync(user, "Passw0rd!");
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
            return user;
        }

        var alice = await User("Alice Berg", "alice@example.test");
        var bob = await User("Bob Lind", "bob@example.test");
        await User("Carol Dahl", "carol@example.test");

        var board = new Board
        {
            Name = "Website relaunch",
            CreatedAt = DateTimeOffset.UtcNow,
            Labels = DefaultLabels(),
            Members =
            [
                new() { User = alice, Role = BoardRole.Owner },
                new() { User = bob, Role = BoardRole.Member },
            ],
        };
        db.Boards.Add(board);
        await db.SaveChangesAsync();

        var today = DateOnly.FromDateTime(DateTime.Now);
        Card Card(string title, string labels, int? due = null, (int Done, int Total) checklist = default,
            string[]? items = null, AppUser[]? assigned = null, string description = "") => new()
        {
            Title = title,
            Description = description,
            DueDate = due is { } days ? today.AddDays(days) : null,
            Labels = [.. labels.Split(',').Select(n => new CardLabel { LabelId = board.Labels.Single(l => l.Name == n).Id })],
            Assignees = [.. (assigned ?? []).Select(u => new CardAssignee { UserId = u.Id })],
            Checklist = [.. Enumerable.Range(0, checklist.Total).Select(i => new ChecklistItem
            {
                Text = items?[i] ?? $"Step {i + 1}", Done = i < checklist.Done, Position = i,
            })],
        };

        void List(string name, params Card[] cards)
        {
            for (var i = 0; i < cards.Length; i++) cards[i].Position = i;
            board.Lists.Add(new BoardList { Name = name, Position = board.Lists.Count, Cards = [.. cards] });
        }

        List("Backlog",
            Card("Write the redirect map", "Content"),
            Card("Choose an analytics tool", "Research", 14, assigned: [bob]),
            Card("Collect customer quotes", "Content,Marketing", checklist: (0, 4)));
        List("In progress",
            Card("Design the pricing page", "Design", 2, (3, 5),
                ["Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                    "Draw the tablet version", "Review with sales"],
                [alice],
                "Show the three plans side by side, with the yearly price first. The comparison table goes below the plans."),
            Card("Move the blog to the new CMS", "Development,Content", -1, (6, 9), assigned: [alice, bob]));
        List("Review",
            Card("Accessibility audit", "Design,Research", 1, (4, 4), assigned: [bob]),
            Card("Contact form with spam filter", "Development", assigned: [alice]));
        List("Done",
            Card("Set up the staging environment", "Development", checklist: (3, 3), assigned: [bob]));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
