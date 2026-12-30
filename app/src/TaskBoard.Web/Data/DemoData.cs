using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

/// <summary>The seed data of TASK.md. Only used in the Development environment, on an empty database.</summary>
public static class DemoData
{
    public const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users, DateOnly today)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        // One transaction, so a crash half way does not leave a database that counts as "not empty".
        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        var board = new Board { Name = "Website relaunch" };
        board.Members.Add(new BoardMember { UserId = alice.Id, Role = BoardRole.Owner });
        board.Members.Add(new BoardMember { UserId = bob.Id, Role = BoardRole.Member });
        board.Labels.AddRange(DefaultLabels.Create());

        BoardList AddList(string name)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void AddCard(
            BoardList list,
            string title,
            string[] labels,
            int? dueInDays = null,
            string[]? done = null,
            string[]? open = null,
            AppUser[]? assigned = null,
            string description = "")
        {
            var card = new Card
            {
                Title = title,
                Description = description,
                DueDate = dueInDays is { } days ? today.AddDays(days) : null,
                Position = list.Cards.Count,
            };

            foreach (var name in labels)
            {
                var label = board.Labels.Single(l => l.Name == name);
                card.Labels.Add(new CardLabel { LabelId = label.Id, Position = card.Labels.Count });
            }

            foreach (var (text, isDone) in (done ?? []).Select(t => (t, true)).Concat((open ?? []).Select(t => (t, false))))
            {
                card.Checklist.Add(new ChecklistItem { Text = text, Done = isDone, Position = card.Checklist.Count });
            }

            foreach (var user in assigned ?? [])
            {
                card.Assignees.Add(new CardAssignee { UserId = user.Id });
            }

            list.Cards.Add(card);
        }

        var backlog = AddList("Backlog");
        var inProgress = AddList("In progress");
        var review = AddList("Review");
        var finished = AddList("Done");

        AddCard(backlog, "Write the redirect map", ["Content"]);
        AddCard(backlog, "Choose an analytics tool", ["Research"], dueInDays: 14, assigned: [bob]);
        AddCard(backlog, "Collect customer quotes", ["Content", "Marketing"], open:
        [
            "Pick five customers to ask", "Send the request", "Get written permission", "Edit the quotes",
        ]);

        AddCard(inProgress, "Design the pricing page", ["Design"], dueInDays: 2, assigned: [alice],
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
            done: ["Compare three layouts", "Agree on the plan names", "Draw the desktop version"],
            open: ["Draw the tablet version", "Review with sales"]);
        AddCard(inProgress, "Move the blog to the new CMS", ["Development", "Content"], dueInDays: -1, assigned: [alice, bob],
            done:
            [
                "Export the old posts", "Set up the content types", "Import the posts", "Import the images",
                "Move the authors", "Check the categories",
            ],
            open: ["Fix internal links", "Set up redirects", "Proofread the newest posts"]);

        AddCard(review, "Accessibility audit", ["Design", "Research"], dueInDays: 1, assigned: [bob],
            done: ["Check colour contrast", "Test with a keyboard", "Test with a screen reader", "Write up the findings"]);
        AddCard(review, "Contact form with spam filter", ["Development"], assigned: [alice]);

        AddCard(finished, "Set up the staging environment", ["Development"], assigned: [bob],
            done: ["Create the server", "Configure the domain", "Add the deploy pipeline"]);

        db.Boards.Add(board);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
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
            : throw new InvalidOperationException(
                $"Could not seed {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
    }
}
