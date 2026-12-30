using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Services;

namespace TaskBoard.Server.Data;

public static class SeedData
{
    private static readonly (string Name, string Color)[] DefaultLabelDefinitions =
    [
        ("Content", "purple"),
        ("Design", "yellow"),
        ("Development", "blue"),
        ("Marketing", "pink"),
        ("Research", "teal")
    ];

    public static List<Label> CreateDefaultLabels() => DefaultLabelDefinitions
        .Select(label => new Label { Name = label.Name, Color = label.Color })
        .ToList();

    public static async Task InitializeAsync(TaskBoardDbContext db, PasswordService passwords, CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken) || await db.Boards.AnyAsync(cancellationToken))
        {
            return;
        }

        var alice = CreateUser("alice@example.test", "Alice Berg", passwords);
        var bob = CreateUser("bob@example.test", "Bob Lind", passwords);
        var carol = CreateUser("carol@example.test", "Carol Dahl", passwords);

        var labels = CreateDefaultLabels();
        var label = labels.ToDictionary(item => item.Name);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var backlog = new TaskList { Name = "Backlog", Position = 0 };
        var inProgress = new TaskList { Name = "In progress", Position = 1 };
        var review = new TaskList { Name = "Review", Position = 2 };
        var done = new TaskList { Name = "Done", Position = 3 };

        AddCard(backlog, "Write the redirect map", "Map every legacy address to its new destination.", null,
            [label["Content"]], [], Items(0), 0, 0);
        AddCard(backlog, "Choose an analytics tool", "Compare privacy, cost, and reporting features.", today.AddDays(14),
            [label["Research"]], [bob], Items(0), 0, 1);
        AddCard(backlog, "Collect customer quotes", "Ask customers for short quotes about the new site.", null,
            [label["Content"], label["Marketing"]], [],
            ["Ask three customers", "Edit the quotes", "Get approval", "Add the quotes to the page"], 0, 2);

        AddCard(inProgress, "Design the pricing page",
            "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.", today.AddDays(2),
            [label["Design"]], [alice],
            ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"], 3, 0);
        AddCard(inProgress, "Move the blog to the new CMS", "Move all posts and check their links and images.", today.AddDays(-1),
            [label["Development"], label["Content"]], [alice, bob], Items(9), 6, 1);

        AddCard(review, "Accessibility audit", "Check keyboard use, contrast, headings, and screen reader labels.", today.AddDays(1),
            [label["Design"], label["Research"]], [bob], Items(4), 4, 0);
        AddCard(review, "Contact form with spam filter", "Add validation and a spam filter to the contact form.", null,
            [label["Development"]], [alice], Items(0), 0, 1);

        AddCard(done, "Set up the staging environment", "Deploy the test site and share the address with the team.", null,
            [label["Development"]], [bob], Items(3), 3, 0);

        var board = new Board
        {
            Name = "Website relaunch",
            Owner = alice,
            Members = [alice, bob],
            Labels = labels,
            Lists = [backlog, inProgress, review, done]
        };

        db.Users.AddRange(alice, bob, carol);
        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static User CreateUser(string email, string name, PasswordService passwords) => new()
    {
        Email = email,
        NormalizedEmail = email.Normalize().ToUpperInvariant(),
        Name = name,
        PasswordHash = passwords.Hash("Passw0rd!")
    };

    private static string[] Items(int count) => Enumerable.Range(1, count).Select(index => $"Checklist item {index}").ToArray();

    private static void AddCard(
        TaskList list,
        string title,
        string description,
        DateOnly? dueDate,
        Label[] labels,
        User[] assignees,
        string[] checklist,
        int doneCount,
        int position)
    {
        list.Cards.Add(new Card
        {
            Title = title,
            Description = description,
            DueDate = dueDate,
            Position = position,
            Labels = labels.ToList(),
            Assignees = assignees.ToList(),
            Checklist = checklist.Select((text, index) => new ChecklistItem
            {
                Text = text,
                IsDone = index < doneCount,
                Position = index
            }).ToList()
        });
    }
}
