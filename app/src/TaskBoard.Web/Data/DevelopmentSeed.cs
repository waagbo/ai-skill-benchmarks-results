using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

/// <summary>Example users and one board, for the Development environment only.</summary>
public static class DevelopmentSeed
{
    public const string Password = "Passw0rd!";

    public static async Task RunAsync(AppDbContext db, UserManager<AppUser> users, DateOnly today,
        CancellationToken cancellation = default)
    {
        if (await db.Users.AnyAsync(cancellation))
        {
            return;
        }

        // All or nothing: a half-seeded database would never be seeded again.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);

        var alice = await CreateUser(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUser(users, "bob@example.test", "Bob Lind");
        await CreateUser(users, "carol@example.test", "Carol Dahl");

        var board = new Board { Name = "Website relaunch", CreatedAt = DateTimeOffset.UtcNow };
        board.Members.Add(new BoardMember { UserId = alice.Id, Role = BoardRole.Owner });
        board.Members.Add(new BoardMember { UserId = bob.Id, Role = BoardRole.Member });

        var content = AddLabel(board, "Content", LabelColor.Purple);
        var design = AddLabel(board, "Design", LabelColor.Yellow);
        var development = AddLabel(board, "Development", LabelColor.Blue);
        var marketing = AddLabel(board, "Marketing", LabelColor.Pink);
        var research = AddLabel(board, "Research", LabelColor.Teal);

        var backlog = AddList(board, "Backlog");
        var inProgress = AddList(board, "In progress");
        var review = AddList(board, "Review");
        var done = AddList(board, "Done");

        AddCard(backlog, "Write the redirect map", [content]);
        AddCard(backlog, "Choose an analytics tool", [research], due: today.AddDays(14), assignees: [bob]);
        AddCard(backlog, "Collect customer quotes", [content, marketing], checklist: Checklist(0,
            "Pick five customers", "Write the questions", "Send the requests", "Ask for permission to publish"));

        var pricing = AddCard(inProgress, "Design the pricing page", [design], due: today.AddDays(2),
            assignees: [alice], checklist: Checklist(3,
                "Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                "Draw the tablet version", "Review with sales"));
        pricing.Description = "Show the three plans side by side, with the yearly price first.\n"
            + "The comparison table goes below the plans.";
        AddCard(inProgress, "Move the blog to the new CMS", [development, content], due: today.AddDays(-1),
            assignees: [alice, bob], checklist: Checklist(6,
                "Export the old posts", "Map the categories", "Import the posts", "Move the images",
                "Set up the authors", "Check the links", "Redirect the old addresses", "Test the feed",
                "Switch over"));

        AddCard(review, "Accessibility audit", [design, research], due: today.AddDays(1), assignees: [bob],
            checklist: Checklist(4,
                "Check the colour contrast", "Test with a keyboard", "Test with a screen reader",
                "Write down the findings"));
        AddCard(review, "Contact form with spam filter", [development], assignees: [alice]);

        AddCard(done, "Set up the staging environment", [development], assignees: [bob], checklist: Checklist(3,
            "Create the server", "Copy the content", "Protect it with a password"));

        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
    }

    private static async Task<AppUser> CreateUser(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(
                $"Seeding {email} failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");
    }

    private static Label AddLabel(Board board, string name, LabelColor color)
    {
        var label = new Label { Id = Guid.CreateVersion7(), Name = name, Color = color };
        board.Labels.Add(label);
        return label;
    }

    private static BoardList AddList(Board board, string name)
    {
        var list = new BoardList { Name = name, Position = board.Lists.Count };
        board.Lists.Add(list);
        return list;
    }

    private static Card AddCard(BoardList list, string title, Label[] labels, DateOnly? due = null,
        AppUser[]? assignees = null, ChecklistItem[]? checklist = null)
    {
        var card = new Card { Title = title, DueDate = due, Position = list.Cards.Count };
        card.Labels.AddRange(labels.Select((label, i) => new CardLabel { LabelId = label.Id, Position = i }));
        card.Assignees.AddRange((assignees ?? []).Select(user => new CardAssignee { UserId = user.Id }));
        card.Checklist.AddRange(checklist ?? []);
        list.Cards.Add(card);
        return card;
    }

    private static ChecklistItem[] Checklist(int done, params string[] items) =>
        items.Select((text, i) => new ChecklistItem { Text = text, Done = i < done, Position = i }).ToArray();
}
