using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Api.Data;

/// <summary>The demo data from TASK.md. Only run in Development, and only on an empty database.</summary>
public static class DevelopmentSeed
{
    public const string Password = "Passw0rd!";

    public static async Task RunAsync(BoardDbContext db, UserManager<User> users)
    {
        if (await db.Users.AnyAsync() || await db.Boards.AnyAsync()) return;

        await using var transaction = await db.Database.BeginTransactionAsync();

        async Task<User> AddUser(string email, string name)
        {
            var user = new User { UserName = email, Email = email, DisplayName = name };
            var result = await users.CreateAsync(user, Password);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
            return user;
        }

        var alice = await AddUser("alice@example.test", "Alice Berg");
        var bob = await AddUser("bob@example.test", "Bob Lind");
        await AddUser("carol@example.test", "Carol Dahl");

        var today = DateOnly.FromDateTime(DateTime.Now);
        var board = new Board { Name = "Website relaunch", CreatedAt = DateTimeOffset.UtcNow };
        board.Members.Add(new() { User = alice, Role = BoardRole.Owner });
        board.Members.Add(new() { User = bob, Role = BoardRole.Member });
        board.Labels.AddRange(DefaultLabels.Create());
        Label L(string name) => board.Labels.Single(l => l.Name == name);

        void AddList(string name, params Card[] cards)
        {
            for (var i = 0; i < cards.Length; i++) cards[i].Position = i;
            board.Lists.Add(new() { Name = name, Position = board.Lists.Count, Cards = [.. cards] });
        }

        Card NewCard(string title, string[] labels, int? due = null, User[]? assigned = null,
            int done = 0, string[]? checklist = null, string description = "") => new()
        {
            Title = title,
            Description = description,
            DueDate = due is { } days ? today.AddDays(days) : null,
            Labels = [.. labels.Select(L)],
            Assignees = [.. assigned ?? []],
            Checklist = [.. (checklist ?? []).Select((text, i) => new ChecklistItem { Text = text, Done = i < done, Position = i })]
        };

        AddList("Backlog",
            NewCard("Write the redirect map", ["Content"]),
            NewCard("Choose an analytics tool", ["Research"], 14, [bob]),
            NewCard("Collect customer quotes", ["Content", "Marketing"], checklist:
                ["Pick customers to ask", "Send the request", "Collect the replies", "Get approval to publish"]));
        AddList("In progress",
            NewCard("Design the pricing page", ["Design"], 2, [alice], 3,
                ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"],
                "Show the three plans side by side, with the yearly price first. The comparison table goes below the plans."),
            NewCard("Move the blog to the new CMS", ["Development", "Content"], -1, [alice, bob], 6,
                ["Export the posts", "Set up the content types", "Import the posts", "Move the images", "Fix internal links",
                 "Set up author pages", "Add redirects", "Check the feed", "Switch over"]));
        AddList("Review",
            NewCard("Accessibility audit", ["Design", "Research"], 1, [bob], 4,
                ["Check colour contrast", "Test with the keyboard", "Test with a screen reader", "Write up the findings"]),
            NewCard("Contact form with spam filter", ["Development"], assigned: [alice]));
        AddList("Done",
            NewCard("Set up the staging environment", ["Development"], assigned: [bob], done: 3, checklist:
                ["Create the server", "Configure the domain", "Add automatic deployment"]));

        db.Boards.Add(board);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}

public static class DefaultLabels
{
    public static IEnumerable<Label> Create() =>
    [
        new() { Name = "Content", Colour = LabelColour.Purple },
        new() { Name = "Design", Colour = LabelColour.Orange },
        new() { Name = "Development", Colour = LabelColour.Blue },
        new() { Name = "Marketing", Colour = LabelColour.Pink },
        new() { Name = "Research", Colour = LabelColour.Teal },
    ];
}
