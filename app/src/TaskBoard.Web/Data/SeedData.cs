using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Web.Data;

/// <summary>Demo data for the Development environment.</summary>
public static class SeedData
{
    private const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users, CancellationToken cancellation = default)
    {
        if (await db.Users.AnyAsync(cancellation) || await db.Boards.AnyAsync(cancellation))
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);

        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        var board = new Board { Name = "Website relaunch" };
        board.Members.Add(new BoardMember { UserId = alice.Id, Role = BoardRole.Owner });
        board.Members.Add(new BoardMember { UserId = bob.Id, Role = BoardRole.Member });
        board.Labels.AddRange(DefaultLabels.All.Select(l => new Label { Name = l.Name, Color = l.Color }));

        var labels = board.Labels.ToDictionary(l => l.Name);
        var today = DateOnly.FromDateTime(DateTime.Today);

        BoardList AddList(string name)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void AddCard(
            BoardList list,
            string title,
            string[] labelNames,
            int? dueInDays = null,
            (string Text, bool Done)[]? checklist = null,
            AppUser[]? assignees = null,
            string description = "")
        {
            var card = new Card
            {
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
                Position = list.Cards.Count,
            };
            card.Labels.AddRange(labelNames.Select((name, index) => new CardLabel { Label = labels[name], Position = index }));
            card.Assignees.AddRange((assignees ?? []).Select(user => new CardAssignee { UserId = user.Id }));
            card.Checklist.AddRange((checklist ?? []).Select((item, index) =>
                new ChecklistItem { Text = item.Text, IsDone = item.Done, Position = index }));
            list.Cards.Add(card);
        }

        var backlog = AddList("Backlog");
        var inProgress = AddList("In progress");
        var review = AddList("Review");
        var done = AddList("Done");

        AddCard(backlog, "Write the redirect map", ["Content"]);
        AddCard(backlog, "Choose an analytics tool", ["Research"], dueInDays: 14, assignees: [bob]);
        AddCard(backlog, "Collect customer quotes", ["Content", "Marketing"], checklist:
        [
            ("List customers to ask", false),
            ("Write the request email", false),
            ("Collect the answers", false),
            ("Get permission to publish", false),
        ]);

        AddCard(inProgress, "Design the pricing page", ["Design"], dueInDays: 2, assignees: [alice],
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
            checklist:
            [
                ("Compare three layouts", true),
                ("Agree on the plan names", true),
                ("Draw the desktop version", true),
                ("Draw the tablet version", false),
                ("Review with sales", false),
            ]);
        AddCard(inProgress, "Move the blog to the new CMS", ["Development", "Content"], dueInDays: -1, assignees: [alice, bob],
            checklist:
            [
                ("Export the old posts", true),
                ("Set up the content model", true),
                ("Import the posts", true),
                ("Move the images", true),
                ("Recreate the categories", true),
                ("Check internal links", true),
                ("Add redirects", false),
                ("Proofread a sample", false),
                ("Switch the blog over", false),
            ]);

        AddCard(review, "Accessibility audit", ["Design", "Research"], dueInDays: 1, assignees: [bob], checklist:
        [
            ("Check colour contrast", true),
            ("Test keyboard navigation", true),
            ("Test with a screen reader", true),
            ("Write up the findings", true),
        ]);
        AddCard(review, "Contact form with spam filter", ["Development"], assignees: [alice]);

        AddCard(done, "Set up the staging environment", ["Development"], assignees: [bob], checklist:
        [
            ("Create the server", true),
            ("Configure deployment", true),
            ("Protect with a password", true),
        ]);

        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
    }

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = name,
        };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException($"Could not seed {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
    }
}
