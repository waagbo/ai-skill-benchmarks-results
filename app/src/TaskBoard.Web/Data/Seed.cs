using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

/// <summary>The data of TASK.md, for development. Its password is public, so it must never reach a deployment.</summary>
public static class Seed
{
    private const string Password = "Passw0rd!";

    public static async Task SeedDevelopmentDataAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

        // All or nothing: a half-filled database would not be filled again.
        await using var transaction = await db.Database.BeginTransactionAsync();

        async Task<AppUser> UserAsync(string email, string name)
        {
            var user = new AppUser { Id = Guid.NewGuid(), UserName = email, Email = email, Name = name };
            var result = await users.CreateAsync(user, Password);
            return result.Succeeded ? user : throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        var alice = await UserAsync("alice@example.test", "Alice Berg");
        var bob = await UserAsync("bob@example.test", "Bob Lind");
        await UserAsync("carol@example.test", "Carol Dahl");

        var board = new Board { Id = Guid.NewGuid(), Name = "Website relaunch", OwnerId = alice.Id };
        db.Boards.Add(board);
        db.Members.AddRange(new BoardMember { BoardId = board.Id, UserId = alice.Id }, new BoardMember { BoardId = board.Id, UserId = bob.Id });

        var labels = new (string Name, LabelColor Color)[]
        {
            ("Content", LabelColor.Purple), ("Design", LabelColor.Orange), ("Development", LabelColor.Blue),
            ("Marketing", LabelColor.Pink), ("Research", LabelColor.Teal),
        }.ToDictionary(
            l => l.Name,
            l => new Label { Id = Guid.NewGuid(), BoardId = board.Id, Name = l.Name, NormalizedName = l.Name.ToUpperInvariant(), Color = l.Color });
        db.Labels.AddRange(labels.Values);

        var lists = 0;
        BoardList List(string name)
        {
            var list = new BoardList { Id = Guid.NewGuid(), BoardId = board.Id, Name = name, Position = lists++ };
            db.Lists.Add(list);
            return list;
        }

        var positions = new Dictionary<Guid, int>();
        void Card(
            BoardList list, string title, string[] labelled, int? dueIn = null, AppUser[]? assigned = null,
            (string Text, bool Done)[]? checklist = null, string description = "")
        {
            var position = positions.GetValueOrDefault(list.Id);
            positions[list.Id] = position + 1;
            var card = new Card
            {
                Id = Guid.NewGuid(),
                BoardId = board.Id,
                ListId = list.Id,
                Title = title,
                Description = description,
                DueDate = dueIn is { } days ? today.AddDays(days) : null,
                Position = position,
            };
            db.Cards.Add(card);
            db.CardLabels.AddRange(labelled.Select(name => new CardLabel { CardId = card.Id, LabelId = labels[name].Id }));
            db.Assignees.AddRange((assigned ?? []).Select(user => new CardAssignee { CardId = card.Id, UserId = user.Id }));
            db.ChecklistItems.AddRange((checklist ?? []).Select((item, i) =>
                new ChecklistItem { Id = Guid.NewGuid(), CardId = card.Id, Text = item.Text, Done = item.Done, Position = i }));
        }

        var backlog = List("Backlog");
        var inProgress = List("In progress");
        var review = List("Review");
        var done = List("Done");

        Card(backlog, "Write the redirect map", ["Content"]);
        Card(backlog, "Choose an analytics tool", ["Research"], dueIn: 14, assigned: [bob]);
        Card(backlog, "Collect customer quotes", ["Content", "Marketing"], checklist:
        [
            ("Pick five customers to ask", false), ("Write the request", false), ("Get permission to publish", false), ("Choose the quotes", false),
        ]);

        Card(inProgress, "Design the pricing page", ["Design"], dueIn: 2, assigned: [alice],
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
            checklist:
            [
                ("Compare three layouts", true), ("Agree on the plan names", true), ("Draw the desktop version", true),
                ("Draw the tablet version", false), ("Review with sales", false),
            ]);
        Card(inProgress, "Move the blog to the new CMS", ["Development", "Content"], dueIn: -1, assigned: [alice, bob], checklist:
        [
            ("Export the old posts", true), ("Set up the content types", true), ("Import the posts", true), ("Move the images", true),
            ("Rebuild the post template", true), ("Keep the old addresses", true), ("Check the links", false), ("Train the writers", false),
            ("Switch off the old blog", false),
        ]);

        Card(review, "Accessibility audit", ["Design", "Research"], dueIn: 1, assigned: [bob], checklist:
        [
            ("Check colour contrast", true), ("Use every page with the keyboard", true), ("Test with a screen reader", true), ("Write up the findings", true),
        ]);
        Card(review, "Contact form with spam filter", ["Development"], assigned: [alice]);

        Card(done, "Set up the staging environment", ["Development"], assigned: [bob], checklist:
        [
            ("Create the server", true), ("Copy the current site", true), ("Protect it with a password", true),
        ]);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
