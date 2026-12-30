using Microsoft.AspNetCore.Identity;
using TaskBoard.Domain;
using TaskBoard.Web.Data.Entities;

namespace TaskBoard.Web.Data;

/// <summary>The data described under "Seed data" in TASK.md.</summary>
internal static class SeedData
{
    private const string Password = "Passw0rd!";

    public static async Task InsertAsync(AppDbContext db, UserManager<AppUser> users, DateOnly today)
    {
        var alice = await AddUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await AddUserAsync(users, "bob@example.test", "Bob Lind");
        await AddUserAsync(users, "carol@example.test", "Carol Dahl");

        var board = NewBoard.Create("Website relaunch", alice.Id);
        board.Members.Add(new Membership { UserId = bob.Id, Role = BoardRole.Member });
        var labels = board.Labels.ToDictionary(l => l.Name);

        Card Card(string title, string[] labelNames, int? dueInDays = null, (int Done, int Total) checklist = default,
            AppUser[]? assigned = null)
        {
            var card = new Card { Title = title, DueDate = dueInDays is { } days ? today.AddDays(days) : null };
            card.Labels.AddRange(labelNames.Select(name => labels[name]));
            card.Assignees.AddRange(assigned ?? []);
            card.Checklist.AddRange(Enumerable.Range(0, checklist.Total).Select(i =>
                new ChecklistItem { Text = $"Step {i + 1}", IsDone = i < checklist.Done, Position = i }));
            return card;
        }

        void List(string name, params Card[] cards)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            for (var i = 0; i < cards.Length; i++)
            {
                cards[i].Position = i;
                list.Cards.Add(cards[i]);
            }

            board.Lists.Add(list);
        }

        List("Backlog",
            Card("Write the redirect map", ["Content"]),
            Card("Choose an analytics tool", ["Research"], dueInDays: 14, assigned: [bob]),
            Card("Collect customer quotes", ["Content", "Marketing"], checklist: (0, 4)));
        List("In progress",
            Card("Design the pricing page", ["Design"], dueInDays: 2, checklist: (3, 5), assigned: [alice]),
            Card("Move the blog to the new CMS", ["Development", "Content"], dueInDays: -1, checklist: (6, 9), assigned: [alice, bob]));
        List("Review",
            Card("Accessibility audit", ["Design", "Research"], dueInDays: 1, checklist: (4, 4), assigned: [bob]),
            Card("Contact form with spam filter", ["Development"], assigned: [alice]));
        List("Done",
            Card("Set up the staging environment", ["Development"], checklist: (3, 3), assigned: [bob]));

        db.Boards.Add(board);
        await db.SaveChangesAsync();
    }

    private static async Task<AppUser> AddUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException($"Seeding {email} failed: {string.Join("; ", result.Errors.Select(e => e.Description))}");
    }
}
