using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Api.Data;

/// <summary>Demo data for the Development environment. The passwords are public, so never run this elsewhere.</summary>
public static class SeedData
{
    private const string Password = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var alice = await AddUser("alice", "Alice Berg", 0);
        var bob = await AddUser("bob", "Bob Lind", 1);
        await AddUser("carol", "Carol Dahl", 2);

        var board = DefaultBoard("Website relaunch", alice.Id);
        board.Members.Add(new BoardMember { UserId = bob.Id });
        var today = DateOnly.FromDateTime(DateTime.Now);

        var backlog = AddList("Backlog");
        var progress = AddList("In progress");
        var review = AddList("Review");
        var done = AddList("Done");

        AddCard(backlog, "Write the redirect map", ["Content"]);
        AddCard(backlog, "Choose an analytics tool", ["Research"], due: 14, assigned: [bob]);
        AddCard(backlog, "Collect customer quotes", ["Content", "Marketing"], checklist: (0,
            ["Pick five customers", "Write the questions", "Send the requests", "Get approval to publish"]));
        AddCard(progress, "Design the pricing page", ["Design"], due: 2, assigned: [alice], checklist: (3,
            ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"]),
            description: "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.");
        AddCard(progress, "Move the blog to the new CMS", ["Development", "Content"], due: -1, assigned: [alice, bob], checklist: (6,
            ["List the old posts", "Set up the post types", "Move the images", "Move the posts", "Move the authors",
             "Move the categories", "Add the redirects", "Check the links", "Switch off the old blog"]));
        AddCard(review, "Accessibility audit", ["Design", "Research"], due: 1, assigned: [bob], checklist: (4,
            ["Check keyboard use", "Check the contrast", "Test with a screen reader", "Write the report"]));
        AddCard(review, "Contact form with spam filter", ["Development"], assigned: [alice]);
        AddCard(done, "Set up the staging environment", ["Development"], assigned: [bob], checklist: (3,
            ["Create the server", "Set up the deployment", "Add the test data"]));

        db.Boards.Add(board);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        async Task<AppUser> AddUser(string login, string name, int tone)
        {
            var email = $"{login}@example.test";
            var user = new AppUser { UserName = email, Email = email, Name = name, Tone = tone };
            var result = await users.CreateAsync(user, Password);
            return result.Succeeded ? user : throw new InvalidOperationException(string.Join(' ', result.Errors.Select(e => e.Description)));
        }

        BoardList AddList(string name)
        {
            var list = new BoardList { Name = name, Position = board.Lists.Count };
            board.Lists.Add(list);
            return list;
        }

        void AddCard(BoardList list, string title, string[] labels, int? due = null, AppUser[]? assigned = null,
            (int Done, string[] Items)? checklist = null, string description = "")
        {
            list.Cards.Add(new Card
            {
                Title = title,
                Description = description,
                Position = list.Cards.Count,
                DueDate = due is { } days ? today.AddDays(days) : null,
                Labels = [.. labels.Select((name, i) => new CardLabel { Label = board.Labels.Single(l => l.Name == name), Position = i })],
                Assignees = [.. (assigned ?? []).Select(u => new CardAssignee { UserId = u.Id })],
                Checklist = [.. (checklist?.Items ?? []).Select((text, i) => new ChecklistItem { Text = text, Done = i < checklist!.Value.Done, Position = i })],
            });
        }
    }

    /// <summary>A new board: its owner and the five standard labels.</summary>
    public static Board DefaultBoard(string name, Guid ownerId) => new()
    {
        Name = name,
        OwnerId = ownerId,
        Members = [new BoardMember { UserId = ownerId }],
        Labels =
        [
            new Label { Name = "Content", Colour = LabelColour.Purple },
            new Label { Name = "Design", Colour = LabelColour.Orange },
            new Label { Name = "Development", Colour = LabelColour.Blue },
            new Label { Name = "Marketing", Colour = LabelColour.Pink },
            new Label { Name = "Research", Colour = LabelColour.Teal },
        ],
    };
}
