using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Api.Data;

/// <summary>Creates the small demo workspace used by the Development environment.</summary>
public static class SeedData
{
    public const string DemoPassword = "Passw0rd!";

    public static readonly (string Name, string ColorKey)[] DefaultLabels =
    [
        ("Content", LabelColors.Content),
        ("Design", LabelColors.Design),
        ("Development", LabelColors.Development),
        ("Marketing", LabelColors.Marketing),
        ("Research", LabelColors.Research),
    ];

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<AppUser> passwordHasher)
    {
        if (await db.Users.AnyAsync() || await db.Boards.AnyAsync())
        {
            return;
        }

        var alice = NewUser("Alice Berg", "alice@example.test", AvatarColors.Green);
        var bob = NewUser("Bob Lind", "bob@example.test", AvatarColors.Peach);
        var carol = NewUser("Carol Dahl", "carol@example.test", AvatarColors.Blue);

        db.Users.AddRange(alice, bob, carol);

        var board = new Board
        {
            Id = Guid.NewGuid(),
            Name = "Website relaunch",
            CreatedAt = DateTime.UtcNow.AddDays(-12),
        };
        db.Boards.Add(board);

        db.BoardMembers.Add(new BoardMember { Board = board, User = alice, Role = BoardRole.Owner });
        db.BoardMembers.Add(new BoardMember { Board = board, User = bob, Role = BoardRole.Member });

        var labels = DefaultLabels
            .Select((definition, position) => new Label
            {
                Id = Guid.NewGuid(),
                Board = board,
                Name = definition.Name,
                ColorKey = definition.ColorKey,
                Position = position,
            })
            .ToList();
        db.Labels.AddRange(labels);

        Label Label(string name) => labels.Single(l => l.Name == name);

        var backlog = NewList(board, "Backlog", 0);
        var inProgress = NewList(board, "In progress", 1);
        var review = NewList(board, "Review", 2);
        var done = NewList(board, "Done", 3);
        db.Lists.AddRange(backlog, inProgress, review, done);

        var today = DateOnly.FromDateTime(DateTime.Today);

        db.Cards.Add(NewCard(backlog, 0,
            "Write the redirect map",
            "List every old URL and the page that replaces it.",
            labels: [Label("Content")]));

        db.Cards.Add(NewCard(backlog, 1,
            "Choose an analytics tool",
            "Compare privacy-friendly options and share a recommendation with the team.",
            dueDate: today.AddDays(14),
            assignees: [bob],
            labels: [Label("Research")]));

        db.Cards.Add(NewCard(backlog, 2,
            "Collect customer quotes",
            "Four quotes for the relaunch page.",
            checklist:
            [
                "Interview five customers",
                "Draft the quote page",
                "Get legal approval",
                "Publish the quotes",
            ],
            labels: [Label("Content"), Label("Marketing")]));

        db.Cards.Add(NewCard(inProgress, 0,
            "Design the pricing page",
            "Show the three plans side by side, with the yearly price first. The comparison table goes below the plans.",
            dueDate: today.AddDays(2),
            checklist:
            [
                "Compare three layouts",
                "Agree on the plan names",
                "Draw the desktop version",
                "Draw the tablet version",
                "Review with sales",
            ],
            checkedCount: 3,
            assignees: [alice],
            labels: [Label("Design")]));

        db.Cards.Add(NewCard(inProgress, 1,
            "Move the blog to the new CMS",
            "Migrate the posts and keep the old links working.",
            dueDate: today.AddDays(-1),
            checklist:
            [
                "Export the old posts",
                "Map the URLs",
                "Set up the new CMS",
                "Import the content",
                "Fix internal links",
                "Set up redirects",
                "Test the blog index",
                "Check the images",
                "Go live",
            ],
            checkedCount: 6,
            assignees: [alice, bob],
            labels: [Label("Development"), Label("Content")]));

        db.Cards.Add(NewCard(review, 0,
            "Accessibility audit",
            "Check every page before launch.",
            dueDate: today.AddDays(1),
            checklist:
            [
                "Run axe on every page",
                "Check keyboard navigation",
                "Verify colour contrast",
                "Fix the findings",
            ],
            checkedCount: 4,
            assignees: [bob],
            labels: [Label("Design"), Label("Research")]));

        db.Cards.Add(NewCard(review, 1,
            "Contact form with spam filter",
            "The form on the contact page.",
            assignees: [alice],
            labels: [Label("Development")]));

        db.Cards.Add(NewCard(done, 0,
            "Set up the staging environment",
            "A place to test the relaunch.",
            checklist:
            [
                "Create the database",
                "Deploy the API",
                "Run the smoke test",
            ],
            checkedCount: 3,
            assignees: [bob],
            labels: [Label("Development")]));

        await db.SaveChangesAsync();

        AppUser NewUser(string name, string email, string avatarColor)
        {
            var user = new AppUser
            {
                Id = Guid.NewGuid(),
                Name = name,
                Email = email,
                AvatarColor = avatarColor,
            };
            user.PasswordHash = passwordHasher.HashPassword(user, DemoPassword);
            return user;
        }
    }

    public static BoardList NewList(Board board, string name, int position) => new()
    {
        Id = Guid.NewGuid(),
        Board = board,
        Name = name,
        Position = position,
    };

    public static Card NewCard(
        BoardList list,
        int position,
        string title,
        string description = "",
        DateOnly? dueDate = null,
        IReadOnlyList<string>? checklist = null,
        int checkedCount = 0,
        IReadOnlyList<AppUser>? assignees = null,
        IReadOnlyList<Label>? labels = null)
    {
        var card = new Card
        {
            Id = Guid.NewGuid(),
            List = list,
            Position = position,
            Title = title,
            Description = description,
            DueDate = dueDate,
            CreatedAt = DateTime.UtcNow,
        };

        if (checklist is not null)
        {
            for (var i = 0; i < checklist.Count; i++)
            {
                card.Checklist.Add(new ChecklistItem
                {
                    Id = Guid.NewGuid(),
                    Card = card,
                    Text = checklist[i],
                    IsCompleted = i < checkedCount,
                    Position = i,
                });
            }
        }

        foreach (var user in assignees ?? [])
        {
            card.Assignees.Add(new CardAssignee { Card = card, User = user, UserId = user.Id });
        }

        var labelPosition = 0;
        foreach (var label in labels ?? [])
        {
            card.Labels.Add(new CardLabel { Card = card, Label = label, LabelId = label.Id, Position = labelPosition++ });
        }

        return card;
    }
}
