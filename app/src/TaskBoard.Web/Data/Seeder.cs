using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

/// <summary>Test data from TASK.md, for Development only. The password is public on purpose.</summary>
public static class Seeder
{
    private const string Password = "Passw0rd!";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct)
    {
        var db = services.GetRequiredService<AppDbContext>();
        if (await db.Users.AnyAsync(ct))
        {
            return;
        }

        var users = services.GetRequiredService<UserManager<AppUser>>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var alice = await CreateUserAsync(users, "alice@example.test", "Alice Berg");
        var bob = await CreateUserAsync(users, "bob@example.test", "Bob Lind");
        await CreateUserAsync(users, "carol@example.test", "Carol Dahl");

        var time = services.GetRequiredService<TimeProvider>();
        db.Boards.Add(WebsiteRelaunch(alice.Id, bob.Id, time));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static Board WebsiteRelaunch(Guid alice, Guid bob, TimeProvider time)
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var board = new Board { Name = "Website relaunch", CreatedAt = time.GetUtcNow() };
        board.Members.Add(new Membership { UserId = alice, Role = BoardRole.Owner });
        board.Members.Add(new Membership { UserId = bob, Role = BoardRole.Member });
        var labels = Label.Starters();
        foreach (var label in labels)
        {
            label.Id = Guid.CreateVersion7();
        }

        board.Labels.AddRange(labels);
        var (content, design, development, marketing, research) = (labels[0], labels[1], labels[2], labels[3], labels[4]);

        CardList AddList(string name)
        {
            var list = new CardList { Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void AddCard(
            CardList list, string title, Label[] with, int? dueIn = null, Guid[]? assigned = null,
            string[]? done = null, string[]? open = null, string description = "")
        {
            var card = new Card
            {
                Title = title,
                Description = description,
                DueDate = dueIn is { } days ? today.AddDays(days) : null,
                Position = list.Cards.Count,
            };
            card.Labels.AddRange(with.Select((label, i) => new CardLabel { LabelId = label.Id, Position = i }));
            card.Assignees.AddRange((assigned ?? []).Select((user, i) => new Assignment { UserId = user, Position = i }));
            var items = (done ?? []).Select(text => (text, done: true)).Concat((open ?? []).Select(text => (text, done: false)));
            card.Checklist.AddRange(items.Select((item, i) => new ChecklistItem { Text = item.text, Done = item.done, Position = i }));
            list.Cards.Add(card);
        }

        var backlog = AddList("Backlog");
        AddCard(backlog, "Write the redirect map", [content]);
        AddCard(backlog, "Choose an analytics tool", [research], dueIn: 14, assigned: [bob]);
        AddCard(backlog, "Collect customer quotes", [content, marketing],
            open: ["Pick five customers", "Write the request email", "Collect the answers", "Get permission to publish"]);

        var inProgress = AddList("In progress");
        AddCard(inProgress, "Design the pricing page", [design], dueIn: 2, assigned: [alice],
            done: ["Compare three layouts", "Agree on the plan names", "Draw the desktop version"],
            open: ["Draw the tablet version", "Review with sales"],
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.");
        AddCard(inProgress, "Move the blog to the new CMS", [development, content], dueIn: -1, assigned: [alice, bob],
            done: ["Export the old posts", "Set up the content types", "Import the posts", "Import the images", "Move the authors", "Check the categories"],
            open: ["Fix internal links", "Add redirects", "Proofread ten posts"]);

        var review = AddList("Review");
        AddCard(review, "Accessibility audit", [design, research], dueIn: 1, assigned: [bob],
            done: ["Test with a keyboard", "Test with a screen reader", "Check the contrast", "Write up the findings"]);
        AddCard(review, "Contact form with spam filter", [development], assigned: [alice]);

        var doneList = AddList("Done");
        AddCard(doneList, "Set up the staging environment", [development], assigned: [bob],
            done: ["Create the server", "Set up deployment", "Add a password"]);

        return board;
    }

    private static async Task<AppUser> CreateUserAsync(UserManager<AppUser> users, string email, string name)
    {
        var user = new AppUser { UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        return result.Succeeded
            ? user
            : throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
