using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

/// <summary>Development data, as described in TASK.md.</summary>
public static class SeedData
{
    public const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users, DateOnly today)
    {
        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        var now = DateTimeOffset.UtcNow;
        var board = new Board { Name = "Website relaunch", CreatedAt = now };
        board.Members.Add(new BoardMember { UserId = alice.Id, Role = BoardRole.Owner, AddedAt = now });
        board.Members.Add(new BoardMember { UserId = bob.Id, Role = BoardRole.Member, AddedAt = now });
        board.Labels.AddRange(DefaultLabels.Create());

        var labels = board.Labels.ToDictionary(l => l.Name);

        BoardList AddList(string name)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void AddCard(
            BoardList list,
            string title,
            string[] cardLabels,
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
            card.Labels.AddRange(cardLabels.Select((name, i) => new CardLabel { Label = labels[name], Position = i }));
            card.Assignees.AddRange((assignees ?? []).Select((user, i) => new CardAssignee { UserId = user.Id, Position = i }));
            card.Checklist.AddRange((checklist ?? []).Select((item, i) => new ChecklistItem { Text = item.Text, Done = item.Done, Position = i }));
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
            ("Pick five customers", false),
            ("Send the request", false),
            ("Edit the answers", false),
            ("Get approval to publish", false),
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
        AddCard(inProgress, "Move the blog to the new CMS", ["Development", "Content"], dueInDays: -1, assignees: [alice, bob], checklist:
        [
            ("Export the old posts", true),
            ("Set up the content types", true),
            ("Import the posts", true),
            ("Move the images", true),
            ("Recreate the categories", true),
            ("Check the internal links", true),
            ("Redirect the old addresses", false),
            ("Update the RSS feed", false),
            ("Proofread a sample of posts", false),
        ]);

        AddCard(review, "Accessibility audit", ["Design", "Research"], dueInDays: 1, assignees: [bob], checklist:
        [
            ("Check keyboard navigation", true),
            ("Check colour contrast", true),
            ("Test with a screen reader", true),
            ("Write up the findings", true),
        ]);
        AddCard(review, "Contact form with spam filter", ["Development"], assignees: [alice]);

        AddCard(done, "Set up the staging environment", ["Development"], assignees: [bob], checklist:
        [
            ("Create the server", true),
            ("Configure the domain", true),
            ("Add the deployment step", true),
        ]);

        db.Boards.Add(board);
        await db.SaveChangesAsync();
    }

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException($"Could not seed {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
    }
}
