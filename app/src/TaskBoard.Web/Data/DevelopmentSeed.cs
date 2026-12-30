using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Data;

/// <summary>The seed data of TASK.md and FOLLOW-UP.md. Development only: the password is published there.</summary>
internal static class DevelopmentSeed
{
    private const string Password = "Passw0rd!";
    private const string BoardName = "Website relaunch";
    private const string AliceEmail = "alice@example.test";
    private const string DaveEmail = "dave@example.test";

    public static async Task ApplyAsync(BoardDbContext db, UserManager<AppUser> users, TimeProvider time)
    {
        if (await db.Users.AnyAsync() || await db.Boards.AnyAsync())
        {
            await AddDaveIfMissingAsync(db, users);
        }
        else
        {
            await SeedAsync(db, users, time);
        }
    }

    private static async Task SeedAsync(BoardDbContext db, UserManager<AppUser> users, TimeProvider time)
    {
        // All or nothing, so an interrupted start is retried instead of leaving half a board.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await CreateUserAsync(users, AliceEmail, "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");
        var dave = await CreateDaveAsync(users);

        var board = new Board { Name = BoardName, CreatedAt = time.GetUtcNow() };
        board.Members.Add(new BoardMember { User = alice, Role = BoardRole.Owner });
        board.Members.Add(new BoardMember { User = bob, Role = BoardRole.Editor });
        board.Members.Add(new BoardMember { User = dave, Role = BoardRole.Viewer });

        var content = AddLabel(board, "Content", LabelColor.Purple);
        var design = AddLabel(board, "Design", LabelColor.Amber);
        var development = AddLabel(board, "Development", LabelColor.Blue);
        var marketing = AddLabel(board, "Marketing", LabelColor.Pink);
        var research = AddLabel(board, "Research", LabelColor.Teal);

        var backlog = AddList(board, "Backlog");
        var inProgress = AddList(board, "In progress");
        var review = AddList(board, "Review");
        var done = AddList(board, "Done");

        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);

        AddCard(board, backlog, "Write the redirect map", [content]);
        AddCard(board, backlog, "Choose an analytics tool", [research], today.AddDays(14), [bob]);
        AddCard(board, backlog, "Collect customer quotes", [content, marketing], checklist: Steps(0, 4));

        var pricing = AddCard(board, inProgress, "Design the pricing page", [design], today.AddDays(2), [alice],
        [
            ("Compare three layouts", true),
            ("Agree on the plan names", true),
            ("Draw the desktop version", true),
            ("Draw the tablet version", false),
            ("Review with sales", false),
        ]);
        pricing.Description = "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.";
        var now = time.GetUtcNow();
        pricing.Comments.Add(new Comment { Author = bob, Text = "The yearly price is missing in the third plan.", CreatedAt = now.AddHours(-2) });
        pricing.Comments.Add(new Comment { Author = alice, Text = "Added. Can you check the wording?", CreatedAt = now.AddHours(-1) });
        AddCard(board, inProgress, "Move the blog to the new CMS", [development, content], today.AddDays(-1), [alice, bob], Steps(6, 9));

        AddCard(board, review, "Accessibility audit", [design, research], today.AddDays(1), [bob], Steps(4, 4));
        AddCard(board, review, "Contact form with spam filter", [development], assignees: [alice]);

        AddCard(board, done, "Set up the staging environment", [development], assignees: [bob], checklist: Steps(3, 3));

        db.Boards.Add(board);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    /// <summary>
    /// For a database from before there were viewers. Only a missing account is added, together with its
    /// membership, so a restart never undoes what the board's owner did later.
    /// </summary>
    private static async Task AddDaveIfMissingAsync(BoardDbContext db, UserManager<AppUser> users)
    {
        if (await users.FindByEmailAsync(DaveEmail) is not null)
        {
            return;
        }

        // The seeded board is the first of its name that Alice made, whether or not it still exists.
        var alice = users.NormalizeEmail(AliceEmail);
        var seeded = await db.Boards
            .Where(b => b.Name == BoardName && b.Members.Any(m => m.Role == BoardRole.Owner && m.User.NormalizedEmail == alice))
            .OrderBy(b => b.CreatedAt)
            .AsNoTracking()
            .FirstOrDefaultAsync();
        if (seeded is not { DeletedAt: null })
        {
            return;
        }

        // Through the board's lock, like every change to a board.
        await using var transaction = await db.LockBoardAsync(seeded.Id, CancellationToken.None);
        var dave = await CreateDaveAsync(users);
        db.BoardMembers.Add(new BoardMember { BoardId = seeded.Id, UserId = dave.Id, Role = BoardRole.Viewer });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static Task<AppUser> CreateDaveAsync(UserManager<AppUser> users) => CreateUserAsync(users, DaveEmail, "Dave Holm");

    private static (string, bool)[] Steps(int done, int total) =>
        [.. Enumerable.Range(1, total).Select(n => ($"Step {n}", n <= done))];

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException($"Seeding failed: {string.Join(", ", result.Errors.Select(e => e.Code))}");
    }

    private static Label AddLabel(Board board, string name, LabelColor color)
    {
        var label = new Label { Name = name, NormalizedName = LabelNames.Normalize(name), Color = color };
        board.Labels.Add(label);
        return label;
    }

    private static BoardList AddList(Board board, string name)
    {
        var list = new BoardList { Name = name, Position = board.Lists.Count };
        board.Lists.Add(list);
        return list;
    }

    private static Card AddCard(
        Board board, BoardList list, string title, Label[] labels, DateOnly? due = null,
        AppUser[]? assignees = null, (string Text, bool Done)[]? checklist = null)
    {
        var card = new Card { Board = board, Title = title, DueDate = due, Position = list.Cards.Count };
        card.Labels.AddRange(labels.Select((label, i) => new CardLabel { Label = label, Position = i }));
        card.Assignees.AddRange((assignees ?? []).Select((user, i) => new CardAssignee { User = user, Position = i }));
        card.Checklist.AddRange((checklist ?? []).Select((item, i) => new ChecklistItem { Text = item.Text, Done = item.Done, Position = i }));
        list.Cards.Add(card);
        return card;
    }
}
