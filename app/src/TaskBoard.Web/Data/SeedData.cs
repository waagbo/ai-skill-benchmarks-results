using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

/// <summary>The data of TASK.md, with the label colours and card order of reference/board.png.</summary>
public static class SeedData
{
    public const string Password = "Passw0rd!";

    public static async Task SeedIfEmptyAsync(
        AppDbContext db, UserManager<AppUser> users, TimeProvider time, CancellationToken cancellation)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);

        // Two servers that start at once must not both seed: the second waits here, then finds users.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(20261228)", cancellation);
        if (await db.Users.AnyAsync(cancellation))
        {
            return;
        }

        var alice = await AddUserAsync(users, "alice@example.test", "Alice Berg", 0);
        var bob = await AddUserAsync(users, "bob@example.test", "Bob Lind", 1);
        await AddUserAsync(users, "carol@example.test", "Carol Dahl", 2);

        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var board = new Board { Id = Guid.CreateVersion7(), Name = "Website relaunch", OwnerId = alice.Id };
        board.Members.Add(new BoardMember { UserId = alice.Id });
        board.Members.Add(new BoardMember { UserId = bob.Id });

        var content = AddLabel(board, "Content", LabelColor.Purple);
        var design = AddLabel(board, "Design", LabelColor.Amber);
        var development = AddLabel(board, "Development", LabelColor.Blue);
        var marketing = AddLabel(board, "Marketing", LabelColor.Pink);
        var research = AddLabel(board, "Research", LabelColor.Teal);

        var backlog = AddList(board, "Backlog");
        var inProgress = AddList(board, "In progress");
        var review = AddList(board, "Review");
        var done = AddList(board, "Done");

        AddCard(board, backlog, "Write the redirect map", [content]);
        AddCard(board, backlog, "Choose an analytics tool", [research], today.AddDays(14), assignees: [bob]);
        AddCard(board, backlog, "Collect customer quotes", [content, marketing],
            checklist: (0, ["Ask the sales team", "Pick five customers", "Write to them", "Get their approval"]));

        var pricing = AddCard(board, inProgress, "Design the pricing page", [design], today.AddDays(2), [alice],
            (3, ["Compare three layouts", "Agree on the plan names", "Draw the desktop version",
                "Draw the tablet version", "Review with sales"]));
        pricing.Description = "Show the three plans side by side, with the yearly price first.\n"
            + "The comparison table goes below the plans.";
        AddCard(board, inProgress, "Move the blog to the new CMS", [development, content], today.AddDays(-1),
            [alice, bob],
            (6, ["Export the posts", "Export the images", "Set up the new CMS", "Import the posts",
                "Import the images", "Check the authors", "Redirect the old addresses", "Test the feed",
                "Switch the menu link"]));

        AddCard(board, review, "Accessibility audit", [design, research], today.AddDays(1), [bob],
            (4, ["Check the keyboard use", "Check the contrast", "Check with a screen reader", "Write the report"]));
        AddCard(board, review, "Contact form with spam filter", [development], assignees: [alice]);

        AddCard(board, done, "Set up the staging environment", [development], assignees: [bob],
            checklist: (3, ["Order the server", "Copy the site", "Protect it with a password"]));

        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
    }

    private static async Task<AppUser> AddUserAsync(UserManager<AppUser> users, string email, string name, int color)
    {
        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = name,
            Color = color,
        };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }

    private static Label AddLabel(Board board, string name, LabelColor color)
    {
        var label = new Label
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            Color = color,
        };
        board.Labels.Add(label);
        return label;
    }

    private static BoardList AddList(Board board, string name)
    {
        var list = new BoardList { Id = Guid.CreateVersion7(), Name = name, Position = board.Lists.Count };
        board.Lists.Add(list);
        return list;
    }

    private static Card AddCard(
        Board board,
        BoardList list,
        string title,
        Label[] labels,
        DateOnly? due = null,
        AppUser[]? assignees = null,
        (int Done, string[] Items)? checklist = null)
    {
        var card = new Card
        {
            Id = Guid.CreateVersion7(),
            BoardId = board.Id,
            Title = title,
            Due = due,
            Position = list.Cards.Count,
        };
        card.Labels.AddRange(labels.Select((label, i) => new CardLabel { LabelId = label.Id, Position = i }));
        card.Assignees.AddRange((assignees ?? []).Select(user => new CardAssignee { UserId = user.Id }));
        if (checklist is var (done, items))
        {
            card.Checklist.AddRange(items.Select((text, i) =>
                new ChecklistItem { Id = Guid.CreateVersion7(), Text = text, Done = i < done, Position = i }));
        }

        list.Cards.Add(card);
        return card;
    }
}
