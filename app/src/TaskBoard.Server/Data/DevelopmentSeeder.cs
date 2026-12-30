using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Boards;

namespace TaskBoard.Server.Data;

/// <summary>Fills an empty database with the sample data of the task description. Development only.</summary>
public static class DevelopmentSeeder
{
    public const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users, TimeProvider time)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        // All or nothing: a half-seeded database would never be seeded again.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await CreateUser(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUser(users, "bob@example.test", "Bob Lind");
        await CreateUser(users, "carol@example.test", "Carol Dahl");

        var board = new Board { Name = "Website relaunch", CreatedAt = time.GetUtcNow() };
        board.Members.Add(new BoardMember { UserId = alice.Id, Role = BoardRole.Owner });
        board.Members.Add(new BoardMember { UserId = bob.Id, Role = BoardRole.Member });
        db.Boards.Add(board);

        var content = AddLabel(board, "Content", LabelColor.Lavender);
        var design = AddLabel(board, "Design", LabelColor.Peach);
        var development = AddLabel(board, "Development", LabelColor.Blue);
        var marketing = AddLabel(board, "Marketing", LabelColor.Pink);
        var research = AddLabel(board, "Research", LabelColor.Teal);

        var backlog = AddList(board, "Backlog");
        var inProgress = AddList(board, "In progress");
        var review = AddList(board, "Review");
        var done = AddList(board, "Done");
        await db.SaveChangesAsync();

        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);

        AddCard(backlog, "Write the redirect map", [content]);
        AddCard(backlog, "Choose an analytics tool", [research], today.AddDays(14), assignees: [bob]);
        AddCard(backlog, "Collect customer quotes", [content, marketing], checklist: Checklist(0,
            "Pick five customers", "Write the request", "Send the request", "Collect the answers"));

        AddCard(inProgress, "Design the pricing page", [design], today.AddDays(2), assignees: [alice],
            checklist: Checklist(3,
                "Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                "Draw the tablet version", "Review with sales"),
            description: "Show the three plans side by side, with the yearly price first.\n"
                + "The comparison table goes below the plans.");
        AddCard(inProgress, "Move the blog to the new CMS", [development, content], today.AddDays(-1),
            assignees: [alice, bob], checklist: Checklist(6,
                "Export the old posts", "Map the categories", "Import the posts", "Move the images",
                "Set up the authors", "Check the links", "Set up redirects", "Proofread ten posts", "Switch over"));

        AddCard(review, "Accessibility audit", [design, research], today.AddDays(1), assignees: [bob],
            checklist: Checklist(4,
                "Test with a keyboard", "Test with a screen reader", "Check the colour contrast", "Write the report"));
        AddCard(review, "Contact form with spam filter", [development], assignees: [alice]);

        AddCard(done, "Set up the staging environment", [development], assignees: [bob],
            checklist: Checklist(3, "Create the server", "Copy the content", "Protect it with a password"));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<AppUser> CreateUser(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(
                $"Could not seed {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
    }

    private static Label AddLabel(Board board, string name, LabelColor color)
    {
        var label = new Label { Name = name, NormalizedName = LabelEndpoints.Normalize(name), Color = color };
        board.Labels.Add(label);
        return label;
    }

    private static BoardList AddList(Board board, string name)
    {
        var list = new BoardList { Name = name, Position = board.Lists.Count };
        board.Lists.Add(list);
        return list;
    }

    private static IEnumerable<ChecklistItem> Checklist(int done, params string[] items) =>
        items.Select((text, position) => new ChecklistItem { Text = text, Position = position, IsDone = position < done });

    private static void AddCard(
        BoardList list,
        string title,
        Label[] labels,
        DateOnly? due = null,
        AppUser[]? assignees = null,
        IEnumerable<ChecklistItem>? checklist = null,
        string description = "")
    {
        var card = new Card
        {
            Title = title,
            Description = description,
            DueDate = due,
            Position = list.Cards.Count,
        };
        card.Labels.AddRange(labels.Select((label, position) => new CardLabel { LabelId = label.Id, Position = position }));
        card.Assignees.AddRange((assignees ?? []).Select(user => new CardAssignee { UserId = user.Id }));
        card.Checklist.AddRange(checklist ?? []);
        list.Cards.Add(card);
    }
}
